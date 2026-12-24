using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

namespace LostDrive
{
    public static class WebBuilder
    {
        const string Scene="Assets/Scenes/Yard.unity";
        [MenuItem("Lost Drive/Check simulation")]
        public static void Check()
        {
            SimulationTests.Run(state=>JsonUtility.FromJson<State>(JsonUtility.ToJson(state)));
            Debug.Log("LOST DRIVE | Simulation tests passed");
        }

        [MenuItem("Lost Drive/Build for Web")]
        public static void Build()
        {
            Check();
            if(!File.Exists(Scene))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                new GameObject("Lost Drive").AddComponent<LostDriveApp>();
                if(!EditorSceneManager.SaveScene(scene,Scene))throw new IOException(Scene);
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
            PlayerSettings.companyName="Ruslan Rodionov";
            PlayerSettings.productName="Lost Drive";
            PlayerSettings.colorSpace=ColorSpace.Gamma;
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.dataCaching=false;
            PlayerSettings.WebGL.exceptionSupport=WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SplashScreen.show=false;
            PlayerSettings.defaultWebScreenWidth=1280;
            PlayerSettings.defaultWebScreenHeight=720;
            EditorUserBuildSettings.development=false;
            EditorUserBuildSettings.webGLBuildSubtarget=WebGLTextureSubtarget.Generic;
            AssetDatabase.SaveAssets();
            string output=Environment.GetEnvironmentVariable("LOST_DRIVE_OUTPUT") ?? "Build/Web";
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{Scene},locationPathName=output,target=BuildTarget.WebGL,options=BuildOptions.None
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
            // Revalidate the player without invalidating the origin-scoped save.
            string Asset(string suffix)
            {
                string path=Directory.GetFiles(output+"/Build","*"+suffix).Single();
                using(var stream=File.OpenRead(path))
                using(var hash=System.Security.Cryptography.SHA256.Create())
                {
                    string version=BitConverter.ToString(hash.ComputeHash(stream),0,8).Replace("-","").ToLowerInvariant();
                    return "Build/"+Path.GetFileName(path)+"?v="+version;
                }
            }
            string template=File.ReadAllText("../scripts/player.html")
                .Replace("__LOADER__",Asset(".loader.js")).Replace("__FRAMEWORK__",Asset(".framework.js"))
                .Replace("__DATA__",Asset(".data")).Replace("__WASM__",Asset(".wasm"));
            File.WriteAllText(output+"/index.html",template);
            foreach (string file in new[] { "onepager.html", "onepager.pdf", "yard.png", "privacy.html" })
                File.Copy("../public/"+file,output+"/"+file,true);
            Debug.Log("LOST DRIVE | Web player complete: "+Path.GetFullPath(output));
        }
    }
}
