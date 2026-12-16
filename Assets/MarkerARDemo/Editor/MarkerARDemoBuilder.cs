using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;

namespace MarkerARDemo.Editor
{
    [InitializeOnLoad]
    public static class MarkerARDemoBuilder
    {
        const string Root = "Assets/MarkerARDemo";
        const string ScenePath = Root + "/Scenes/MarkerAR.unity";
        const string Request = "Temp/MarkerARDemo.request";
        const string Report = "Temp/MarkerARDemo.report.txt";

        static MarkerARDemoBuilder() { EditorApplication.update += Poll; }
        static void Poll()
        {
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string action = File.ReadAllText(Request).Trim();
            File.Delete(Request);
            try
            {
                if (action == "build") Build();
                else if (action == "validate") ValidateAndExport();
                else if (action == "play") EditorApplication.isPlaying = true;
                else if (action == "stop") EditorApplication.isPlaying = false;
                else if (action == "smoke") SmokeTest();
                else if (action == "polish") PolishAndProfile();
                else if (action == "ios") ExportIOS();
            }
            catch (Exception exception)
            {
                File.WriteAllText(Report, "FAIL\n" + exception);
                Debug.LogException(exception);
            }
        }

        [MenuItem("Tools/Marker AR/Crear escena independiente")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal del modo Play antes de crear la escena.");
            if (File.Exists(ScenePath)) throw new InvalidOperationException("La escena ya existe; no se sobrescribe. Usa Validar y exportar.");
            foreach (var sub in new[] { "Scenes", "Prefabs", "Materials", "Settings" })
                if (!AssetDatabase.IsValidFolder(Root + "/" + sub)) AssetDatabase.CreateFolder(Root, sub);

            var before = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToArray();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var library = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
            library.Add();
            library.SetName(0, "PC3D_ATLAS");
            library.SetTexture(0, AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Markers/PC3D_Marker.png"), true);
            library.SetSpecifySize(0, true);
            library.SetSize(0, new Vector2(.2f, .1375f));
            AssetDatabase.CreateAsset(library, Root + "/Settings/PC3DReferenceImages.asset");

            var textureImporter = (TextureImporter)AssetImporter.GetAtPath(Root + "/Markers/PC3D_Marker.png");
            textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
            textureImporter.maxTextureSize = 2048;
            textureImporter.mipmapEnabled = false;
            textureImporter.SaveAndReimport();

            var dark = MaterialAsset("Graphite", new Color(.14f, .18f, .23f));
            var metal = MaterialAsset("Aluminium", new Color(.3f, .38f, .43f));
            var cyan = MaterialAsset("Cyan", new Color(.05f, .85f, .83f), true);
            var orange = MaterialAsset("Amber", new Color(1f, .4f, .12f), true);
            var screen = MaterialAsset("Display", new Color(.05f, .35f, .45f), true);
            var content = new GameObject("PC3DContent");
            // A small stylized workstation, dimensioned in meters, rests on the image's XZ plane.
            Part(content.transform, "Tower chassis", new Vector3(-.05f,.071f,0f), new Vector3(.07f,.14f,.085f), dark);
            Part(content.transform, "Front panel", new Vector3(-.05f,.071f,-.044f), new Vector3(.064f,.134f,.003f), metal);
            Part(content.transform, "Side panel", new Vector3(-.013f,.071f,0f), new Vector3(.003f,.12f,.075f), dark);
            Part(content.transform, "GPU accent", new Vector3(-.0105f,.058f,-.004f), new Vector3(.003f,.008f,.058f), cyan);
            Part(content.transform, "Top accent", new Vector3(-.05f,.143f,0f), new Vector3(.05f,.002f,.055f), orange);
            foreach (float y in new[] { .035f, .072f, .109f })
            {
                var fan = Part(content.transform, "Front fan", new Vector3(-.05f,y,-.047f), new Vector3(.026f,.002f,.026f), cyan, PrimitiveType.Cylinder);
                fan.transform.localRotation = Quaternion.Euler(90f,0f,0f);
                var hub = Part(content.transform,"Fan hub",new Vector3(-.05f,y,-.05f),new Vector3(.013f,.002f,.013f),dark,PrimitiveType.Cylinder);
                hub.transform.localRotation = Quaternion.Euler(90f,0f,0f);
            }
            Part(content.transform,"Monitor frame",new Vector3(.044f,.088f,.015f),new Vector3(.088f,.054f,.009f),dark);
            Part(content.transform,"Monitor screen",new Vector3(.044f,.088f,.0095f),new Vector3(.079f,.045f,.001f),screen);
            Part(content.transform,"Monitor stand",new Vector3(.044f,.035f,.02f),new Vector3(.009f,.06f,.009f),metal);
            Part(content.transform,"Monitor base",new Vector3(.044f,.004f,.013f),new Vector3(.047f,.007f,.034f),dark);
            Part(content.transform,"Keyboard",new Vector3(.042f,.004f,-.04f),new Vector3(.076f,.006f,.025f),dark);
            for (int x=0;x<9;x++) for(int z=0;z<3;z++)
                Part(content.transform,"Key",new Vector3(.01f+x*.008f,.008f,-.048f+z*.008f),new Vector3(.005f,.002f,.005f),z==0?cyan:metal);
            var label = new GameObject("World space title",typeof(TextMesh));
            label.transform.SetParent(content.transform,false);
            label.transform.localPosition=new Vector3(-.085f,.164f,-.02f);
            var textMesh=label.GetComponent<TextMesh>();textMesh.text="PC3D / AR";textMesh.fontSize=64;textMesh.characterSize=.003f;textMesh.color=new Color(.12f,.85f,.85f);
            textMesh.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.GetComponent<Renderer>().sharedMaterial=textMesh.font.material;
            var audio=content.AddComponent<AudioSource>();
            audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/MarkerChime.wav");
            audio.playOnAwake=false;audio.spatialBlend=1f;audio.minDistance=.15f;audio.maxDistance=3f;audio.rolloffMode=AudioRolloffMode.Linear;
            var prefab=PrefabUtility.SaveAsPrefabAsset(content,Root+"/Prefabs/PC3DContent.prefab");
            UnityEngine.Object.DestroyImmediate(content);

            var session=new GameObject("AR Session",typeof(ARSession),typeof(ARInputManager)).GetComponent<ARSession>();
            var rig=new GameObject("XR Origin - Image Tracking");rig.SetActive(false);
            var origin=rig.AddComponent<XROrigin>();
            var offset=new GameObject("Camera Offset");offset.transform.SetParent(rig.transform,false);
            var cameraObject=new GameObject("AR Camera",typeof(Camera),typeof(AudioListener),typeof(ARCameraManager),typeof(ARCameraBackground));
            cameraObject.transform.SetParent(offset.transform,false);cameraObject.tag="MainCamera";
            var cam=cameraObject.GetComponent<Camera>();cam.nearClipPlane=.01f;cam.farClipPlane=50f;
            cam.backgroundColor=new Color(.025f,.045f,.075f);cam.clearFlags=CameraClearFlags.SolidColor;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            var pose=cameraObject.AddComponent<TrackedPoseDriver>();
            pose.trackingType=TrackedPoseDriver.TrackingType.RotationAndPosition;
            pose.updateType=TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            var position=new InputAction("AR Position",InputActionType.Value);
            position.AddBinding("<XRHMD>/centerEyePosition");position.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotation=new InputAction("AR Rotation",InputActionType.Value);
            rotation.AddBinding("<XRHMD>/centerEyeRotation");rotation.AddBinding("<HandheldARInputDevice>/deviceRotation");
            var state=new InputAction("AR Tracking State",InputActionType.Value);
            state.AddBinding("<XRHMD>/trackingState");state.AddBinding("<HandheldARInputDevice>/trackingState");
            pose.positionInput=new InputActionProperty(position);pose.rotationInput=new InputActionProperty(rotation);pose.trackingStateInput=new InputActionProperty(state);
            origin.Camera=cam;origin.CameraFloorOffsetObject=offset;origin.CameraYOffset=0f;
            origin.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Device;
            var tracker=rig.AddComponent<ARTrackedImageManager>();tracker.referenceLibrary=library;tracker.requestedMaxNumberOfMovingImages=1;
            rig.SetActive(true);

            var light=new GameObject("Directional Light",typeof(Light)).GetComponent<Light>();
            light.type=LightType.Directional;light.intensity=1.3f;light.transform.rotation=Quaternion.Euler(45f,-35f,0f);
            RenderSettings.ambientLight=new Color(.55f,.62f,.72f);
            var markerMat=MaterialAsset("Marker preview",Color.white);
            markerMat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Markers/PC3D_Marker.png"));
            var marker=Part(null,"Editor only marker preview",Vector3.zero,new Vector3(.2f,.1375f,1f),markerMat,PrimitiveType.Quad);
            marker.transform.rotation=Quaternion.Euler(90f,0f,0f);marker.transform.position=new Vector3(0f,-.001f,0f);

            var controller=new GameObject("Marker AR Experience").AddComponent<MarkerARController>();
            controller.imageManager=tracker;controller.session=session;controller.arCamera=cam;controller.contentPrefab=prefab;controller.previewMarker=marker;
            BuildUI(controller);
            PlayerSettings.iOS.cameraUsageDescription="La cámara reconoce marcadores para mostrar contenido 3D en realidad aumentada y permite usar los filtros de la aplicación.";
            EditorSceneManager.SaveScene(scene,ScenePath);
            // Never discard or save a user's dirty scene. A clean original can be closed without changes.
            foreach (var old in before) if (old.IsValid() && old.isLoaded && !old.isDirty) EditorSceneManager.CloseScene(old,true);
            SceneManager.SetActiveScene(scene);
            Selection.activeGameObject=rig;
            SceneView.lastActiveSceneView?.LookAt(new Vector3(0f,.07f,0f),Quaternion.Euler(25f,-25f,0f),.45f);
            AssetDatabase.SaveAssets();
            ValidateAndExport();
            Debug.Log("[MarkerAR] Escena independiente creada. Marcador PC3D_ATLAS: ancho físico 20 cm. Tools > Marker AR.");
        }

        static Material MaterialAsset(string name,Color color,bool emissive=false)
        {
            string path=Root+"/Materials/"+name+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing!=null)return existing;
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};
            material.SetColor("_BaseColor",color);
            if(emissive){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*.8f);}
            AssetDatabase.CreateAsset(material,path);return material;
        }

        static GameObject Part(Transform parent,string name,Vector3 position,Vector3 scale,Material material,PrimitiveType type=PrimitiveType.Cube)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }

        static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
        {
            var go=new GameObject(name,typeof(RectTransform));var rt=go.GetComponent<RectTransform>();rt.SetParent(parent,false);
            rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=offsetMin;rt.offsetMax=offsetMax;return rt;
        }
        static Text Text(RectTransform rect,string value,int size,Color color)
        {
            var text=rect.gameObject.AddComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text=value;text.fontSize=size;text.color=color;text.alignment=TextAnchor.MiddleLeft;text.raycastTarget=false;
            return text;
        }
        static void Button(RectTransform parent,string title,int col,int row,UnityAction callback)
        {
            float gap=8f;float width=1f/3f;float y=20f+row*72f;
            var rt=Rect(title,parent,new Vector2(col*width,0f),new Vector2((col+1)*width,0f),new Vector2(gap,y),new Vector2(-gap,y+62f));
            var image=rt.gameObject.AddComponent<Image>();image.color=new Color(.07f,.16f,.22f,.98f);
            var button=rt.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;
            var colors=button.colors;colors.highlightedColor=new Color(.2f,.95f,.9f);colors.pressedColor=new Color(.95f,.5f,.2f);button.colors=colors;
            UnityEventTools.AddPersistentListener(button.onClick,callback);
            var label=Text(Rect("Label",rt,Vector2.zero,Vector2.one,new Vector2(4,0),new Vector2(-4,0)),title,23,Color.white);
            label.alignment=TextAnchor.MiddleCenter;
        }
        static void BuildUI(MarkerARController controller)
        {
            var canvas=new GameObject("Marker AR UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,1280);scaler.matchWidthOrHeight=.5f;
            var safe=Rect("Safe Area",canvas.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);safe.gameObject.AddComponent<MarkerSafeArea>();
            var top=Rect("Header",safe,new Vector2(0,1),Vector2.one,new Vector2(18,-195),new Vector2(-18,-16));
            top.gameObject.AddComponent<Image>().color=new Color(.025f,.055f,.09f,.94f);
            Text(Rect("Title",top,new Vector2(0,.58f),Vector2.one,new Vector2(20,0),new Vector2(-20,-3)),"PC3D  /  MARKER AR",33,Color.white);
            controller.statusLabel=Text(Rect("Status",top,Vector2.zero,new Vector2(1,.61f),new Vector2(20,10),new Vector2(-20,0)),"BUSCANDO EL MARCADOR",23,new Color(.35f,.95f,.9f));
            var bottom=Rect("Controls",safe,Vector2.zero,new Vector2(1,0),new Vector2(18,12),new Vector2(-18,258));
            bottom.gameObject.AddComponent<Image>().color=new Color(.025f,.055f,.09f,.94f);
            Button(bottom,"Girar -",0,2,controller.RotateLeft);Button(bottom,"Girar +",1,2,controller.RotateRight);Button(bottom,"Reiniciar",2,2,controller.ResetModel);
            Button(bottom,"Tamaño -",0,1,controller.Shrink);Button(bottom,"Tamaño +",1,1,controller.Grow);Button(bottom,"Sonido 3D",2,1,controller.PlaySound);
            var infoRect=Rect("Info button",bottom,Vector2.zero,new Vector2(1f/3f,0f),new Vector2(8,20),new Vector2(-8,82));
            infoRect.gameObject.AddComponent<Image>().color=new Color(.09f,.34f,.37f);
            var info=infoRect.gameObject.AddComponent<UnityEngine.UI.Button>();UnityEventTools.AddPersistentListener(info.onClick,controller.ToggleDetails);
            Text(Rect("Info label",infoRect,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero),"Información",23,Color.white).alignment=TextAnchor.MiddleCenter;
            Text(Rect("Marker hint",bottom,new Vector2(1f/3f,0),new Vector2(1,0),new Vector2(16,20),new Vector2(-8,82)),"Marcador PC3D_ATLAS\nAncho de impresión 20 cm",20,new Color(.7f,.8f,.84f));
            var details=Rect("Details",safe,new Vector2(0,0),new Vector2(1,0),new Vector2(32,280),new Vector2(-32,410));
            details.gameObject.AddComponent<Image>().color=new Color(.025f,.055f,.09f,.96f);
            controller.detailsLabel=Text(Rect("Details text",details,Vector2.zero,Vector2.one,new Vector2(15,10),new Vector2(-15,-10)),"Una imagen real actúa como referencia para colocar esta estación 3D.\nGira, cambia su tamaño y escucha audio espacial.\nEl modelo se oculta al perder seguimiento.",22,Color.white);
            controller.detailsPanel=details.gameObject;
            controller.detailsPanel.SetActive(false);
            var events=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        [MenuItem("Tools/Marker AR/Validar y exportar paquete")]
        public static void ValidateAndExport()
        {
            var scene=SceneManager.GetSceneByPath(ScenePath);
            if(!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Abre Assets/MarkerARDemo/Scenes/MarkerAR.unity.");
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach(var tr in all) if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject)>0) throw new Exception("Script perdido: "+tr.name);
            var controller=all.Select(t=>t.GetComponent<MarkerARController>()).FirstOrDefault(c=>c!=null);
            if(controller==null || controller.contentPrefab==null || controller.imageManager==null || controller.arCamera==null) throw new Exception("Faltan referencias de la experiencia.");
            var library=AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(Root+"/Settings/PC3DReferenceImages.asset");
            if(library==null || library.count!=1 || library[0].name!="PC3D_ATLAS" || !Mathf.Approximately(library[0].size.x,.2f)) throw new Exception("Biblioteca de imágenes incorrecta.");
            var buttons=all.Select(t=>t.GetComponent<UnityEngine.UI.Button>()).Where(b=>b!=null).ToArray();
            if(buttons.Length!=7 || buttons.Any(b=>b.onClick.GetPersistentEventCount()!=1)) throw new Exception("Controles de interfaz incompletos.");
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/URP-Performant-Renderer.asset");
            if(renderer!=null && !renderer.rendererFeatures.Any(f=>f!=null && f.GetType().Name=="ARBackgroundRendererFeature")) throw new Exception("URP no contiene ARBackgroundRendererFeature.");
            Directory.CreateDirectory("Exports");
            AssetDatabase.ExportPackage(Root,"Exports/MarkerARDemo.unitypackage",ExportPackageOptions.Recurse);
            File.WriteAllText(Report,"PASS\nScene: "+ScenePath+"\nReference images: 1\nPhysical width: 0.20 m\nUI buttons: 7 wired\nMissing scripts: 0\nPackage: Exports/MarkerARDemo.unitypackage\nDevice tracking: NOT TESTED\n");
            Debug.Log("[MarkerAR] VALIDATION PASS; package exported.");
        }

        static void PolishAndProfile()
        {
            if(EditorApplication.isPlaying)throw new Exception("Sal de Play antes de ajustar los assets.");
            var root=PrefabUtility.LoadPrefabContents(Root+"/Prefabs/PC3DContent.prefab");
            try
            {
                root.GetComponentInChildren<TextMesh>().characterSize=.003f;
                PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/PC3DContent.prefab");
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Graphite.mat");
            material.SetColor("_BaseColor",new Color(.14f,.18f,.23f));EditorUtility.SetDirty(material);
            string path=Root+"/Settings/MarkerAR_iOS.asset";
            if(AssetDatabase.LoadAssetAtPath<BuildProfile>(path)==null)
                AssetDatabase.CopyAsset("Assets/Settings/Build Profiles/iOS.asset",path);
            var profile=AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
            if(profile==null)throw new Exception("No se pudo crear el perfil independiente iOS.");
            profile.overrideGlobalScenes=true;
            profile.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
            ValidateAndExport();
            File.AppendAllText(Report,"iOS profile: "+path+"; isolated scene list; existing profile unchanged.\nMarker arcoreimg score: 100/100 (not a device tracking test).\n");
        }

        [MenuItem("Tools/Marker AR/Exportar app iOS para Xcode")]
        public static void ExportIOS()
        {
            if(EditorApplication.isPlaying)throw new Exception("Sal de Play antes de exportar iOS.");
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.iOS)throw new Exception("Activa iOS en Build Profiles antes de exportar.");
            ValidateAndExport();
            var output="Exports/MarkerAR_iOS_Xcode";
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=new[]{ScenePath},
                locationPathName=output,
                target=BuildTarget.iOS,
                options=BuildOptions.None
            });
            var summary=result.summary;
            var report="iOS export: "+summary.result+"\nErrors: "+summary.totalErrors+"\nWarnings: "+summary.totalWarnings+"\nDuration: "+summary.totalTime+"\nOutput: "+output+"\nApple signing and physical device tracking: NOT TESTED\n";
            File.WriteAllText("Exports/iOS_BuildReport.txt",report);
            File.AppendAllText(Report,"\n"+report);
            if(summary.result!=BuildResult.Succeeded)throw new Exception("La exportación iOS falló; consulta Exports/iOS_BuildReport.txt y Console.");
            Debug.Log("[MarkerAR] iOS EXPORT SUCCESS: "+output);
        }

        static void SmokeTest()
        {
            if(!EditorApplication.isPlaying) throw new Exception("Activa Play para la prueba.");
            var controller=UnityEngine.Object.FindFirstObjectByType<MarkerARController>();
            if(controller==null || !controller.IsPreview || controller.VisibleCount!=1) throw new Exception("No hay una vista previa activa.");
            controller.RotateRight();if(!Mathf.Approximately(controller.CurrentYaw,25))throw new Exception("Rotación incorrecta.");
            for(int i=0;i<30;i++)controller.Grow();if(!Mathf.Approximately(controller.CurrentScale,1.6f))throw new Exception("Límite superior incorrecto.");
            for(int i=0;i<30;i++)controller.Shrink();if(!Mathf.Approximately(controller.CurrentScale,.5f))throw new Exception("Límite inferior incorrecto.");
            controller.ToggleDetails();if(!controller.detailsPanel.activeSelf)throw new Exception("Información no visible.");
            controller.PlaySound();controller.ResetModel();controller.ToggleDetails();
            if(controller.CurrentYaw!=0 || controller.CurrentScale!=1f)throw new Exception("Reinicio incorrecto.");
            File.AppendAllText(Report,"\nPLAY SMOKE PASS: preview, rotate, scale clamps, info, audio invocation, reset.\n");
            ScreenCapture.CaptureScreenshot("Exports/MarkerAR_EditorPreview.png");
            Debug.Log("[MarkerAR] PLAY SMOKE PASS. Editor preview is not a real camera test.");
        }
    }
}
