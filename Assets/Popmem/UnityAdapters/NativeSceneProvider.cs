using System;
using System.Linq;
using Popmem.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Popmem.UnityAdapters
{
    public interface IWorldProvider : IDisposable
    { bool Pending { get; } void Load(string scenePath,Action<FixedFixture> ready,Action<Exception> failed); }
    // Native SceneManager owns async work. Cancellation prevents publication; Unity loads cannot be cancelled.
    // A disposed pending provider retains only its own completion handler until it can unload the arriving scene.
    public sealed class NativeSceneProvider : IWorldProvider
    {
        bool disposed; string path=""; AsyncOperation operation;
        Action<FixedFixture> ready; Action<Exception> failed;
        public bool Pending { get { return operation!=null&&!operation.isDone; } }
        public AsyncOperation Unloading { get; private set; }
        public void Load(string scenePath,Action<FixedFixture> ready,Action<Exception> failed)
        {
            Guard.Require(!disposed&&operation==null,"scene-lifecycle","provider loads only once");
            Guard.Require(!SceneManager.GetSceneByPath(scenePath).isLoaded,"duplicate-scene","fixture already loaded");
            path=scenePath;this.ready=ready;this.failed=failed;
            operation=SceneManager.LoadSceneAsync(scenePath,LoadSceneMode.Additive);
            Guard.Require(operation!=null,"scene-load","SceneManager returned no operation");operation.completed+=Loaded;
        }
        void Loaded(AsyncOperation completed)
        {
            completed.completed-=Loaded;var scene=SceneManager.GetSceneByPath(path);
            if(disposed) { if(scene.isLoaded)Unloading=SceneManager.UnloadSceneAsync(scene);return; }
            try {
                var fixtures=scene.GetRootGameObjects().Select(x=>x.GetComponent<FixedFixture>()).Where(x=>x!=null).ToArray();
                Guard.Require(fixtures.Length==1,"fixture-root","scene must contain exactly one explicit FixedFixture root");
                var callback=ready;ready=null;callback(fixtures[0]);failed=null;
            } catch(Exception e) { var callback=failed;ready=null;failed=null;if(callback!=null)callback(e);else Debug.LogError("POPMEM scene callback failed: "+e.GetType().Name); }
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;ready=null;failed=null;
            if(!Pending&&path.Length>0) { var scene=SceneManager.GetSceneByPath(path);if(scene.isLoaded)Unloading=SceneManager.UnloadSceneAsync(scene); }
        }
    }
}
