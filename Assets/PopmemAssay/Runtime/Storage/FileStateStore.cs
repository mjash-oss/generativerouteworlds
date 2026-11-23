using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Popmem.Domain;

namespace Popmem.Application
{
    public enum WriteStage { TemporaryWritten, Flushed, Validated, BeforeCommit, AfterCommit }
    [Serializable] public sealed class StoredEnvelope
    {
        public int schema_version=1;
        public string record_type="", payload_sha256="", payload_json="";
    }
    public sealed class FileStateStore : IStateStore
    {
        readonly string root; readonly FileStream lease; readonly int ownerThread;
        readonly Action<WriteStage,string> fault;
        bool disposed, writing, disposeRequested;
        public FileStateStore(string dedicatedDummyRoot,Action<WriteStage,string> fault=null)
        {
            Guard.Require(!string.IsNullOrEmpty(dedicatedDummyRoot)&&Path.IsPathRooted(dedicatedDummyRoot),"store-root","absolute dedicated dummy root required");
            root=Path.GetFullPath(dedicatedDummyRoot); RejectReparseAncestors(root);
            Directory.CreateDirectory(root); RejectReparseAncestors(root);
            lease=new FileStream(Path.Combine(root,"writer.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            ownerThread=Thread.CurrentThread.ManagedThreadId; this.fault=fault;
        }
        public bool Exists(string key) { Check(); return File.Exists(PathFor(key)); }
        public T Read<T>(string key)
        {
            Check(); string path=PathFor(key);
            Guard.Require(File.Exists(path),"missing-record",key+"; required dependency absent");
            return Decode<T>(File.ReadAllText(path,new UTF8Encoding(false,true)));
        }
        public void Write<T>(string key,T value,bool immutable=false)
        {
            Check(); Guard.Require(!writing,"store-reentrancy","single synchronous writer");
            string path=PathFor(key),payload=JsonRecords.Write(value);
            var envelope=new StoredEnvelope { record_type=typeof(T).FullName,payload_json=payload,payload_sha256=JsonRecords.HashText(payload) };
            string serialized=JsonRecords.Write(envelope);
            if(immutable&&File.Exists(path)) {
                var previous=Read<T>(key);
                Guard.Require(JsonRecords.Write(previous)==payload,"immutable-conflict",key); return;
            }
            string temporary=path+".tmp."+Guid.NewGuid().ToString("N");
            writing=true;
            try {
                byte[] bytes=new UTF8Encoding(false,true).GetBytes(serialized);
                using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                    stream.Write(bytes,0,bytes.Length); Inject(WriteStage.TemporaryWritten,key);
                    stream.Flush(true); Inject(WriteStage.Flushed,key);
                }
                // Verify the on-disk temporary bytes, not merely the in-memory object.
                var verified=Decode<T>(File.ReadAllText(temporary,new UTF8Encoding(false,true)));
                Guard.Require(JsonRecords.Write(verified)==payload,"write-verification","roundtrip differs");
                Inject(WriteStage.Validated,key); Inject(WriteStage.BeforeCommit,key);
                if(File.Exists(path)) File.Replace(temporary,path,path+".previous",true);
                else File.Move(temporary,path);
                Inject(WriteStage.AfterCommit,key); // Failure here is deliberately commit-uncertain; reopen, do not blindly retry.
            }
            finally {
                writing=false;
                // Preserve uncommitted temporary files for inspection. They are never selected for automatic recovery.
                if(disposeRequested) CloseLease();
            }
        }
        public string CommittedPathForTesting(string key) { Check(); return PathFor(key); }
        static T Decode<T>(string text)
        {
            var e=JsonRecords.Read<StoredEnvelope>(text); Guard.Version(e.schema_version,"storage envelope");
            Guard.Require(e.record_type==typeof(T).FullName,"record-type","stored type does not match requested type");
            Guard.Hash(e.payload_sha256,"payload hash");
            Guard.Require(JsonRecords.HashText(e.payload_json)==e.payload_sha256,"corrupt-record","payload checksum mismatch; original preserved");
            return JsonRecords.Read<T>(e.payload_json);
        }
        string PathFor(string key)
        {
            Guard.Require(key!=null&&Regex.IsMatch(key,@"^[a-z0-9][a-z0-9_-]{0,95}\z"),"unsafe-path","store keys contain only a-z, 0-9, underscore and hyphen");
            RejectReparseAncestors(root); string path=Path.Combine(root,key+".json");
            if(File.Exists(path)) Guard.Require((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,"unsafe-path","symlink/reparse target rejected");
            return path;
        }
        static void RejectReparseAncestors(string path)
        {
            var directory=new DirectoryInfo(path);
            while(directory!=null) { if(directory.Exists) Guard.Require((directory.Attributes&FileAttributes.ReparsePoint)==0,"unsafe-path","reparse ancestor rejected"); directory=directory.Parent; }
        }
        void Check()
        {
            if(disposed||disposeRequested) throw new ObjectDisposedException(nameof(FileStateStore));
            Guard.Require(Thread.CurrentThread.ManagedThreadId==ownerThread,"store-thread","reference store is main-thread, single-writer only");
        }
        void Inject(WriteStage stage,string key) { fault?.Invoke(stage,key); Check(); }
        void CloseLease() { if(disposed) return; disposed=true; lease.Dispose(); }
        public void Dispose() { if(writing) { disposeRequested=true; return; } CloseLease(); }
    }
    public static class ImmutableRecords
    {
        public static ManifestRef Put<T>(IStateStore store,string kind,string id,T value)
        {
            Guard.Id(id,"manifest id"); string hash=JsonRecords.Hash(value),key=kind+"_"+hash;
            store.Write(key,value,true); return new ManifestRef(id,hash,kind);
        }
        public static T Get<T>(IStateStore store,ManifestRef reference,string kind)
        {
            Guard.Reference(reference,kind);
            T value=store.Read<T>(kind+"_"+reference.sha256);
            Guard.Require(JsonRecords.Hash(value)==reference.sha256,"manifest-mismatch","immutable reference hash differs"); return value;
        }
    }
}
