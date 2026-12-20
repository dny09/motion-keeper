using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

namespace MotionKeeper3D
{
    public static class MotionKeeperSetup
    {
        private const string ScenePath="Assets/Scenes/MotionKeeper.unity";
        [InitializeOnLoadMethod]
        static void FirstOpen()
        {
            EditorApplication.delayCall+=()=>{
                if(EditorApplication.isPlayingOrWillChangePlaymode||Application.isBatchMode)return;
                if (!SessionState.GetBool("MotionKeeper.Opened",false)) { SessionState.SetBool("MotionKeeper.Opened",true); if (!File.Exists(ScenePath) || string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path)) CreateScene(); }
            };
        }
        [MenuItem("Motion Keeper/Preparar escena")]
        public static void CreateScene()
        {
            if(!Directory.Exists("Assets/Scenes"))Directory.CreateDirectory("Assets/Scenes");
            if(!File.Exists(ScenePath))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                new GameObject("Motion Keeper 3D").AddComponent<MotionKeeperGame>();
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
            else EditorSceneManager.OpenScene(ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PlayerSettings.productName="Motion Keeper 3D";
            PlayerSettings.companyName="Motion Keeper";
            PlayerSettings.bundleVersion=MotionKeeperGame.Version;
            PlayerSettings.colorSpace=ColorSpace.Linear;
            // Keep the Standard shader reachable in player builds via a Resources material.
            const string materialPath="Assets/Resources/MotionKeeperBase.mat";
            if(!Directory.Exists("Assets/Resources"))Directory.CreateDirectory("Assets/Resources");
            if(AssetDatabase.LoadAssetAtPath<Material>(materialPath)==null)
            {
                Shader shader=Shader.Find("Standard");
                if(shader!=null)AssetDatabase.CreateAsset(new Material(shader),materialPath);
            }
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Motion Keeper/Compilar para navegador (WebGL)")]
        public static void BuildWeb()
        {
            BuildWebTo(Path.GetFullPath("Builds/WebGL"));
        }

        // GameCI calls this method in batch mode. Assets is unity/Assets,
        // so the parent of the Unity project is the repository workspace.
        public static void BuildWebCI()
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
            BuildWebTo(Path.Combine(root,"build","WebGL","MotionKeeper3D"));
        }

        private static void BuildWebTo(string output)
        {
            CreateScene();
            if(Application.isBatchMode) FootworkCheck.Run();
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL,BuildTarget.WebGL))
                throw new System.Exception("Instala Web Build Support en Unity Hub.");
            // GitHub Pages cannot set custom headers for compressed Unity files.
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback=false;
            Directory.CreateDirectory(output);
            var report=BuildPipeline.BuildPlayer(new[]{ScenePath},output,BuildTarget.WebGL,BuildOptions.None);
            if(report.summary.result!=BuildResult.Succeeded)
                throw new System.Exception("Falló la compilación WebGL: "+report.summary.result);
            string index=Path.Combine(output,"index.html");
            if(!File.Exists(index))
                throw new System.Exception("El build no generó index.html.");
            // Keep a held touch on the game canvas from scrolling or zooming the mobile page.
            string html=File.ReadAllText(index);
            const string mobileStyle = @"<style>
                #unity-canvas { touch-action:none }
                body { overscroll-behavior:none }
                @media (pointer:coarse) and (orientation:landscape) {
                    html,body { margin:0; overflow:hidden; background:#08151a }
                    #unity-container { position:fixed!important; inset:0!important; transform:none!important;
                        width:100%!important; height:100%!important }
                    #unity-canvas { display:block; width:100%!important; height:100%!important }
                    #unity-footer { display:none }
                }
            </style>";
            File.Copy(Path.Combine(Application.dataPath,"../Web/controls.js"),Path.Combine(output,"controls.js"),true);
            File.WriteAllText(index,html.Replace("</head>",mobileStyle+"<script src='controls.js'></script></head>"));
            Debug.Log("Motion Keeper 3D WebGL: "+output);
        }
    }
}
