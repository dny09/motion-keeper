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
            CreateScene();
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL,BuildTarget.WebGL))
                throw new System.Exception("Instala Web Build Support en Unity Hub.");
            // Uncompressed build avoids needing special response headers on GitHub Pages.
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            Directory.CreateDirectory("Builds");
            var report=BuildPipeline.BuildPlayer(new[]{ScenePath},"Builds/WebGL",BuildTarget.WebGL,BuildOptions.None);
            if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Falló la compilación WebGL: "+report.summary.result);
            Debug.Log("Compilación WebGL: unity/Builds/WebGL. No se publica automáticamente.");
        }
    }
}
