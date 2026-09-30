using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Popmem.Application;
using Popmem.Domain;
using Popmem.UnityAdapters;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Popmem.Editor
{
    public static class CandidateBuild
    {
        public const string TargetEditor="6000.0.62f1";
        public static readonly string[] ScenePaths={"Assets/Popmem/Scenes/Launch.unity","Assets/Popmem/Scenes/Fixture.unity"};
        // These authored files define the meaning of scene_sha256; this is a SOURCE identity, not a hash of GPU output.
        public static readonly string[] SourceStampPaths={
            "Assets/Popmem/Domain/Determinism.cs",
            "Assets/Popmem/Domain/FixtureWorld.cs",
            "Assets/Popmem/Resources/FixtureInput.inputactions",
            "Assets/Popmem/Resources/FixtureTheme.tss",
            "Assets/Popmem/Resources/FixtureUI.uss",
            "Assets/Popmem/Resources/FixtureUI.uxml",
            "Assets/Popmem/Scenes/Fixture.unity",
            "Assets/Popmem/Scenes/Launch.unity",
            "Assets/Popmem/UnityAdapters/BootstrapRoot.cs",
            "Assets/Popmem/UnityAdapters/CubeSignalView.cs",
            "Assets/Popmem/UnityAdapters/DummyKinematicMover.cs",
            "Assets/Popmem/UnityAdapters/FixedFixture.cs",
            "Assets/Popmem/UnityAdapters/FixturePresenter.cs",
            "Assets/Popmem/UnityAdapters/IFixtureHost.cs",
            "Assets/Popmem/UnityAdapters/NativeInputAndMovement.cs",
            "Assets/Popmem/UnityAdapters/NativePulseExecutor.cs",
            "Assets/Popmem/UnityAdapters/NativeSceneProvider.cs",
            "Assets/Popmem/UnityAdapters/PrimitiveObjectView.cs"
        };
        [MenuItem("POPMEM/Validate and configure fixed fixture")]
        public static void Setup()
        {
            Guard.Require(UnityEngine.Application.unityVersion==TargetEditor,"editor-pin","expected "+TargetEditor+"; do not silently migrate this frozen candidate");
            foreach(string path in ScenePaths)Guard.Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null,"missing-scene",path);
            VerifyStamp();
            var actions=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Popmem/Resources/FixtureInput.inputactions");
            Guard.Require(actions!=null,"missing-ui-input","native project-wide UI input actions missing");
            InputSystem.actions=actions; // Official setter is EDIT MODE ONLY. No runtime global input replacement.
            EditorBuildSettings.scenes=ScenePaths.Select(x=>new EditorBuildSettingsScene(x,true)).ToArray();
            PlayerSettings.companyName="POPMEM QA";PlayerSettings.productName="Route Memory Candidate";
            PlayerSettings.runInBackground=true;
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone,ApiCompatibilityLevel.NET_Standard);
            var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input=settings.FindProperty("activeInputHandler");Guard.Require(input!=null,"settings-api","pinned editor activeInputHandler missing");
            Guard.Require(input.intValue==1,"input-backend","select Input System Package (New), restart editor, then rerun setup");
            // Keep the built-in unlit material shader in stripped players; no custom rendering framework.
            var graphics=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            Guard.Require(graphics.Length>0,"graphics-settings","open the project once to import native graphics settings");
            var serialized=new SerializedObject(graphics[0]);var shaders=serialized.FindProperty("m_AlwaysIncludedShaders");
            var shader=Shader.Find("Unlit/Color");Guard.Require(shader!=null&&shaders!=null,"native-shader","Unlit/Color inclusion unavailable");
            bool found=false;for(int i=0;i<shaders.arraySize;i++)if(shaders.GetArrayElementAtIndex(i).objectReferenceValue==shader)found=true;
            if(!found){int i=shaders.arraySize;shaders.InsertArrayElementAtIndex(i);shaders.GetArrayElementAtIndex(i).objectReferenceValue=shader;serialized.ApplyModifiedPropertiesWithoutUndo();}
            AssetDatabase.SaveAssets();Debug.Log("POPMEM_SETUP_PASS fixed authored fixture configured; no world generation");
        }
        public static void VerifyStamp()
        {
            string project=Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,".."));
            using(var data=new MemoryStream()) {
                foreach(string path in SourceStampPaths.OrderBy(x=>x,StringComparer.Ordinal)) {
                    byte[] name=Encoding.UTF8.GetBytes(path),bytes=File.ReadAllBytes(Path.Combine(project,path));
                    WriteLength(data,name.Length);data.Write(name,0,name.Length);WriteLength(data,bytes.Length);data.Write(bytes,0,bytes.Length);
                }
                string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(data.ToArray())).Replace("-","").ToLowerInvariant();
                var stamp=JsonRecords.Read<FixtureStamp>(File.ReadAllText(Path.Combine(project,"Assets/Popmem/Resources/FixtureStamp.json")));
                Guard.Require(hash==stamp.scene_sha256,"source-stamp-mismatch","authored fixture changed; review explicitly, do not auto-refresh the frozen expectation");
            }
        }
        static void WriteLength(Stream stream,int value) { uint n=(uint)value;stream.WriteByte((byte)(n>>24));stream.WriteByte((byte)(n>>16));stream.WriteByte((byte)(n>>8));stream.WriteByte((byte)n); }
        public static void BuildPlayer()
        {
            Setup();string[] args=Environment.GetCommandLineArgs();string targetText=Argument(args,"--qa-build-target"),output=Argument(args,"--qa-build-output");
            BuildTarget target;
            switch(targetText) {case "windows":target=BuildTarget.StandaloneWindows64;break;case "linux":target=BuildTarget.StandaloneLinux64;break;case "macos":target=BuildTarget.StandaloneOSX;break;default:throw new ContractException("build-target","use windows, linux or macos; iOS deferred");}
            Guard.Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target),"build-module","requested platform module is not installed");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=ScenePaths,locationPathName=output,target=target,options=BuildOptions.Development });
            Debug.Log("POPMEM_BUILD_RESULT "+report.summary.result+" errors="+report.summary.totalErrors+" warnings="+report.summary.totalWarnings+" bytes="+report.summary.totalSize);
            Guard.Require(report.summary.result==BuildResult.Succeeded&&report.summary.totalErrors==0,"build-failed","inspect native build log");
        }
        static string Argument(string[] args,string name) { int i=Array.IndexOf(args,name);Guard.Require(i>=0&&i+1<args.Length,"build-argument",name);return args[i+1]; }
    }
}
