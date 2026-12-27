using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using System;
public static class BuildDeskMeow
{
    public static void Create()
    {
        const string asset="Assets/Maple.fbx";
        var imp=(ModelImporter)AssetImporter.GetAtPath(asset);
        if(imp.animationType!=ModelImporterAnimationType.Generic || !imp.importBlendShapes || !imp.preserveHierarchy)
        {
            imp.animationType=ModelImporterAnimationType.Generic;
            imp.importBlendShapes=true;
            imp.preserveHierarchy=true;
            imp.SaveAndReimport();
        }
        var tex=(TextureImporter)AssetImporter.GetAtPath("Assets/Maple.png");
        if(tex.npotScale!=TextureImporterNPOTScale.None||tex.textureCompression!=TextureImporterCompression.Uncompressed)
        {
            tex.npotScale=TextureImporterNPOTScale.None;
            tex.textureCompression=TextureImporterCompression.Uncompressed;
            tex.SaveAndReimport();
        }
        PlayerSettings.colorSpace=ColorSpace.Gamma;
        PlayerSettings.companyName="DeskMeow";
        PlayerSettings.productName="桌喵 DeskMeow";
        // 每次重建场景时一并指定应用图标，保证全新导入和本机打包一致。
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/DeskMeow.png");
        if(!icon)throw new Exception("缺少桌喵图标");
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,new[]{icon},IconKind.Application);
        PlayerSettings.defaultScreenWidth=420;
        PlayerSettings.defaultScreenHeight=560;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.runInBackground=true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{UnityEngine.Rendering.GraphicsDeviceType.Direct3D11});
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(asset));
        var body=model.GetComponentInChildren<SkinnedMeshRenderer>();
        foreach(var b in body.bones) Debug.Log("Bone "+b.name+" "+b.position.ToString("F3"));
        var mesh=body.sharedMesh;
        Debug.Log("Maple mesh "+mesh.bounds+" "+body.bounds+" "+mesh.blendShapeCount);
        if(mesh.blendShapeCount==0 || body.bones.Length!=63||!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1))throw new Exception("模型数据缺失");
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Honey.mat");
        if(!mat){mat=new Material(Shader.Find("Maple/Satin"));AssetDatabase.CreateAsset(mat,"Assets/Honey.mat");}
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Maple.png");
        EditorUtility.SetDirty(mat);
        body.sharedMaterial=mat;
        PrefabUtility.RecordPrefabInstancePropertyModifications(body);
        var camera=new GameObject("Main Camera").AddComponent<Camera>();
        camera.orthographic=true;camera.orthographicSize=1.02f;
        camera.transform.position=new Vector3(0,.875f,4);
        camera.transform.rotation=Quaternion.Euler(0,180,0);
        camera.backgroundColor=Color.clear;camera.clearFlags=CameraClearFlags.SolidColor;
        camera.allowHDR=false;
        camera.gameObject.AddComponent<Maple>().body=body;
        const string path="Assets/DeskMeow.unity";
        EditorSceneManager.SaveScene(scene,path);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new[]{path},"Windows/DeskMeow.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Windows 构建失败");
    }
}
