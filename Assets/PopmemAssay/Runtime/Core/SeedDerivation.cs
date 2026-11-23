using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Popmem.Domain
{
    public static class SeedDerivation
    {
        public const string Version="popmem.seed.v1";
        public static string Hash(params string[] parts)
        {
            Guard.Require(parts!=null,"seed-parts","null seed input");
            using(var stream=new MemoryStream())
            {
                foreach(var part in new[]{Version}.Concat(parts))
                {
                    Guard.Require(part!=null,"seed-part","null is not an empty seed part");
                    byte[] bytes=new UTF8Encoding(false,true).GetBytes(part);
                    uint n=(uint)bytes.Length;
                    stream.WriteByte((byte)(n>>24)); stream.WriteByte((byte)(n>>16)); stream.WriteByte((byte)(n>>8)); stream.WriteByte((byte)n);
                    stream.Write(bytes,0,bytes.Length);
                }
                return Sha256(stream.ToArray());
            }
        }
        public static string Sha256(byte[] bytes)
        { using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant(); }
        public static double Uniform(string key)
        {
            Guard.Hash(key,"random key");
            ulong first=ulong.Parse(key.Substring(0,16),NumberStyles.HexNumber,CultureInfo.InvariantCulture);
            return (first>>11)/9007199254740992.0; // 53 high bits, exactly [0,1).
        }
        public static string DayRoot(string participantRoot,string world,string day) { return Hash(participantRoot,world,day,"day"); }
        public static string BaseDrive(string dayRoot,string session,string slot) { return Hash(dayRoot,session,slot,"drive"); }
    }
}
