#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MXBikesMobile.Editor
{
    public static class MXDemoSceneBuilder
    {
        [MenuItem("MX Bikes Mobile/Create Playable Demo Scene")]
        public static void CreateDemo()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            RenderSettings.ambientLight = new Color(.55f, .56f, .58f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.68f, .72f, .75f);
            RenderSettings.fogDensity = .003f;

            Material dirt = Mat("Dirt Track", new Color(.30f, .19f, .11f));
            Material grass = Mat("Trackside Grass", new Color(.16f, .25f, .12f));
            Material rubber = Mat("Tyre Rubber", new Color(.035f, .035f, .04f));
            Material metal = Mat("Bike Frame", new Color(.12f, .14f, .16f), .65f);
            Material plastics = Mat("Bike Plastics", new Color(.82f, .12f, .035f));
            Material riderMat = Mat("Rider Gear", new Color(.07f, .10f, .16f));
            Material helmetMat = Mat("Helmet", new Color(.92f, .92f, .86f), .35f);

            MakeCube("Dirt Circuit", new Vector3(0,-.18f,80), new Vector3(22,.35f,230), dirt);
            MakeCube("Left Grass", new Vector3(-17,-.3f,80), new Vector3(12,.25f,230), grass);
            MakeCube("Right Grass", new Vector3(17,-.3f,80), new Vector3(12,.25f,230), grass);
            MakeRamp("Tabletop Jump", new Vector3(0,.35f,28), new Vector3(7,.9f,8), dirt);
            MakeRamp("Landing Ramp", new Vector3(0,.25f,43), new Vector3(7,.8f,9), dirt);
            MakeRamp("Small Roller", new Vector3(0,.12f,76), new Vector3(6,.45f,4), dirt);
            for (int i=0;i<14;i++)
            {
                float z = 8 + i*15;
                MakeCube("Track Marker L", new Vector3(-10,.35f,z), new Vector3(.35f,.7f,.35f), plastics);
                MakeCube("Track Marker R", new Vector3(10,.35f,z), new Vector3(.35f,.7f,.35f), plastics);
            }

            var root = new GameObject("MX Bike - Player");
            root.transform.position = new Vector3(0,1.15f,0);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 115f;
            rb.drag = .02f;
            rb.angularDrag = 1.8f;
            rb.constraints = RigidbodyConstraints.None;
            var frame = MakeChild(root.transform,"Main Frame",PrimitiveType.Cube,new Vector3(0,0,0),new Vector3(.32f,.38f,1.05f),metal);
            var engine = MakeChild(root.transform,"Engine",PrimitiveType.Cube,new Vector3(0,-.25f,.05f),new Vector3(.42f,.42f,.42f),metal);
            var frontMount = new GameObject("Front Wheel Mount").transform;
            frontMount.SetParent(root.transform,false); frontMount.localPosition = new Vector3(0,-.15f,.92f);
            var rearMount = new GameObject("Rear Wheel Mount").transform;
            rearMount.SetParent(root.transform,false); rearMount.localPosition = new Vector3(0,-.15f,-.72f);
            MakeWheel(root.transform,"Front Wheel",new Vector3(0,-.5f,.92f),rubber);
            MakeWheel(root.transform,"Rear Wheel",new Vector3(0,-.5f,-.72f),rubber);
            MakeChild(root.transform,"Front Fork",PrimitiveType.Cylinder,new Vector3(0,-.02f,.74f),new Vector3(.09f,.48f,.09f),metal).transform.localRotation = Quaternion.Euler(20,0,0);
            MakeChild(root.transform,"Handlebar",PrimitiveType.Cylinder,new Vector3(0,.35f,.78f),new Vector3(.045f,.48f,.045f),metal).transform.localRotation = Quaternion.Euler(0,0,90);
            var rider = MakeChild(root.transform,"Rider",PrimitiveType.Capsule,new Vector3(0,.53f,-.05f),new Vector3(.42f,.72f,.32f),riderMat);
            MakeChild(root.transform,"Helmet",PrimitiveType.Sphere,new Vector3(0,1.05f,.10f),new Vector3(.34f,.34f,.34f),helmetMat);
            var col = root.AddComponent<CapsuleCollider>(); col.center = new Vector3(0,0,0); col.radius=.32f; col.height=1.25f;
            var physics = root.AddComponent<MotorcyclePhysicsController>();
            physics.front.mount=frontMount; physics.rear.mount=rearMount;
            physics.front.radius=.34f; physics.rear.radius=.34f;
            physics.visualBike=frame.transform; physics.visualRider=rider.transform;

            var input = root.AddComponent<DemoInputBridge>(); input.bike=physics;
            var cam = Camera.main;
            if (cam)
            {
                cam.transform.position = new Vector3(0,4,-8);
                cam.transform.rotation = Quaternion.Euler(14,0,0);
                var follow = cam.gameObject.AddComponent<DemoCameraFollow>(); follow.target=root.transform;
            }
            var light = Object.FindFirstObjectByType<Light>();
            if (light) { light.transform.rotation=Quaternion.Euler(50,-30,0); light.intensity=1.25f; }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene,"Assets/MXMobileDemo.unity");
            Selection.activeGameObject=root;
            Debug.Log("MX Bikes Mobile demo scene created at Assets/MXMobileDemo.unity. Press Play; use WASD in Editor.");
        }

        static Material Mat(string name,Color color,float metallic=0f)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader) shader=Shader.Find("Standard");
            var m=new Material(shader); m.name=name; m.color=color; m.SetFloat("_Metallic",metallic); return m;
        }
        static GameObject MakeCube(string name,Vector3 pos,Vector3 scale,Material mat)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=name; g.transform.position=pos; g.transform.localScale=scale; g.GetComponent<Renderer>().sharedMaterial=mat; return g;
        }
        static GameObject MakeChild(Transform parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Material mat)
        {
            var g=GameObject.CreatePrimitive(type); g.name=name; g.transform.SetParent(parent,false); g.transform.localPosition=pos; g.transform.localScale=scale; g.GetComponent<Renderer>().sharedMaterial=mat; return g;
        }
        static void MakeWheel(Transform parent,string name,Vector3 pos,Material mat)
        {
            var w=MakeChild(parent,name,PrimitiveType.Cylinder,pos,new Vector3(.34f,.11f,.34f),mat);
            w.transform.localRotation=Quaternion.Euler(0,0,90);
        }
        static void MakeRamp(string name,Vector3 pos,Vector3 scale,Material mat)
        {
            var r=MakeCube(name,pos,scale,mat); r.transform.rotation=Quaternion.Euler(-8,0,0);
        }
    }
}
#endif