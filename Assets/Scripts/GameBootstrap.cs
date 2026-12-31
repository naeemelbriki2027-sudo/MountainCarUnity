using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// مغامرات الجبال الوعرة — نسخة Unity 6.
/// كل شيء يُبنى برمجياً عند بدء التشغيل: تضاريس جبلية ووادٍ ونهر،
/// طريق ترابي متعرج، ألف شجرة صنوبر، بيك أب بيج بفيزياء عجلات
/// حقيقية (WheelCollider)، كاميرا مطاردة ومقصورة، تحكم لمسي،
/// وخمس مهام بنقاط عبور. لا يحتاج أي ربط يدوي في المحرر.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    private Rigidbody carRb;
    private Transform carBody;
    private WheelCollider[] wheels;
    private Transform[] wheelMeshes;
    private Camera cam;
    private Text hudText;
    private float throttle, brake, steerInput;
    private int mission, checkpoint;
    private Vector3[] checkpoints;
    private string[] missionNames = {
        "Mission 1: Supplies to the summit village",
        "Mission 2: Rescue the climber",
        "Mission 3: Collect the supply crates",
        "Mission 4: Snow peak race",
        "Mission 5: Night valley crossing" };
    private bool cockpit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var go = new GameObject("MountainCarGame");
        go.AddComponent<GameBootstrap>();
    }

    private void Start()
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        BuildEnvironment();
        BuildCar();
        BuildUi();
        StartMission(0);
    }

    // ---------- البيئة ----------
    private static float RoadX(float z) { return Mathf.Sin(z * 0.012f) * 26f; }
    private static float RoadY(float z) { return z * 0.045f + Mathf.Sin(z * 0.02f) * 3f; }

    private static float Height(float x, float z)
    {
        float d = x - RoadX(z);
        float road = RoadY(z);
        float cliff = Mathf.Max(0f, -d - 7f);
        float valley = Mathf.Max(0f, d - 7f);
        float h = road + cliff * cliff * 0.055f + cliff * 0.9f;
        h -= Mathf.Min(valley * 1.15f, 17f);
        h += Mathf.Max(0f, valley - 46f) * 1.5f;
        h += Mathf.PerlinNoise(x * 0.02f, z * 0.02f) * 7f * Mathf.Clamp01(Mathf.Abs(d) / 18f);
        h += Mathf.PerlinNoise(x * 0.11f, z * 0.11f) * 1.4f * Mathf.Clamp01(Mathf.Abs(d) / 10f);
        return h;
    }

    private void BuildEnvironment()
    {
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.88f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 420f;
        RenderSettings.ambientLight = new Color(0.45f, 0.50f, 0.58f);

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.25f;
        sun.color = new Color(1f, 0.94f, 0.84f);
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

        cam = Camera.main;
        if (cam == null) cam = new GameObject("Camera").AddComponent<Camera>();
        cam.farClipPlane = 900f;
        cam.backgroundColor = new Color(0.62f, 0.76f, 0.90f);
        cam.clearFlags = CameraClearFlags.SolidColor;

        // شبكة التضاريس بألوان رؤوس بحسب الارتفاع والميل
        int nx = 110, nz = 220;
        float x0 = -150f, x1 = 190f, z0 = -40f, z1 = 760f;
        var verts = new List<Vector3>(); var cols = new List<Color>(); var tris = new List<int>();
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)nx);
                float z = Mathf.Lerp(z0, z1, j / (float)nz);
                float h = Height(x, z);
                verts.Add(new Vector3(x, h, z));
                float d = Mathf.Abs(x - RoadX(z));
                Color c;
                if (d < 5.2f) c = new Color(0.76f, 0.66f, 0.50f);            // الطريق الترابي
                else if (h > RoadY(z) + 16f) c = new Color(0.52f, 0.46f, 0.40f); // صخر الجرف
                else if (h < RoadY(z) - 13f) c = new Color(0.30f, 0.52f, 0.34f); // سهل الوادي
                else c = new Color(0.42f, 0.58f, 0.36f);                       // عشب المنحدر
                cols.Add(c);
            }
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, b = a + 1, c2 = a + nx + 1, d2 = c2 + 1;
                tris.Add(a); tris.Add(c2); tris.Add(b);
                tris.Add(b); tris.Add(c2); tris.Add(d2);
            }
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        var terrain = new GameObject("Terrain");
        terrain.AddComponent<MeshFilter>().mesh = mesh;
        var mr = terrain.AddComponent<MeshRenderer>();
        mr.material = new Material(Resources.Load<Shader>("VertexColor"));
        terrain.AddComponent<MeshCollider>().sharedMesh = mesh;

        // النهر في قاع الوادي
        var river = GameObject.CreatePrimitive(PrimitiveType.Plane);
        river.name = "River";
        river.transform.position = new Vector3(64f, -14.5f, 360f);
        river.transform.localScale = new Vector3(2.2f, 1f, 80f);
        var rm = river.GetComponent<MeshRenderer>();
        rm.material = new Material(Shader.Find("Standard"));
        rm.material.color = new Color(0.15f, 0.42f, 0.62f, 0.85f);
        rm.material.SetFloat("_Metallic", 0.6f);
        rm.material.SetFloat("_Glossiness", 0.9f);
        Destroy(river.GetComponent<Collider>());

        // ألف شجرة صنوبر
        var trunkMat = Mat(new Color(0.36f, 0.24f, 0.15f));
        var pineMat = Mat(new Color(0.13f, 0.38f, 0.20f));
        var rnd = new System.Random(7);
        int placed = 0, guard = 0;
        while (placed < 1000 && guard++ < 20000)
        {
            float z = (float)rnd.NextDouble() * 740f;
            float side = rnd.NextDouble() < 0.66 ? 1f : -1f;
            float x = RoadX(z) + side * (10f + (float)rnd.NextDouble() * 95f);
            float h = Height(x, z);
            if (h < RoadY(z) - 15.5f) continue; // لا أشجار في النهر
            float s = 0.8f + (float)rnd.NextDouble() * 0.7f;
            var tree = new GameObject("Pine");
            tree.transform.position = new Vector3(x, h, z);
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0, 1.2f * s, 0);
            trunk.transform.localScale = new Vector3(0.35f * s, 1.2f * s, 0.35f * s);
            trunk.GetComponent<MeshRenderer>().material = trunkMat;
            for (int k = 0; k < 3; k++)
            {
                var cone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cone.transform.SetParent(tree.transform, false);
                cone.transform.localPosition = new Vector3(0, (2.6f + k * 1.7f) * s, 0);
                float w = (3.4f - k * 0.9f) * s;
                cone.transform.localScale = new Vector3(w, 2.6f * s, w);
                cone.GetComponent<MeshRenderer>().material = pineMat;
                Destroy(cone.GetComponent<Collider>());
            }
            placed++;
        }
    }

    private static Material Mat(Color c)
    {
        var m = new Material(Shader.Find("Standard"));
        m.color = c;
        return m;
    }

    private GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Color c)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = name;
        b.transform.SetParent(parent, false);
        b.transform.localPosition = pos;
        b.transform.localScale = size;
        b.GetComponent<MeshRenderer>().material = Mat(c);
        Destroy(b.GetComponent<Collider>());
        return b;
    }

    // ---------- البيك أب البيج ----------
    private void BuildCar()
    {
        var car = new GameObject("Pickup");
        car.transform.position = new Vector3(RoadX(0), RoadY(0) + 1.2f, 0);
        carRb = car.AddComponent<Rigidbody>();
        carRb.mass = 1600f;
        carRb.centerOfMass = new Vector3(0, -0.35f, 0);
        carBody = car.transform;

        Color beige = new Color(0.85f, 0.77f, 0.60f);
        Color dark = new Color(0.16f, 0.17f, 0.18f);
        Color glass = new Color(0.13f, 0.22f, 0.29f);
        Color stripe = new Color(0.72f, 0.16f, 0.08f);

        Box(carBody, "body", new Vector3(0, 0.75f, 0), new Vector3(1.95f, 0.85f, 5.3f), beige);
        Box(carBody, "cabin", new Vector3(0, 1.55f, 0.55f), new Vector3(1.85f, 0.85f, 1.7f), beige);
        Box(carBody, "glass", new Vector3(0, 1.58f, 0.62f), new Vector3(1.88f, 0.62f, 1.55f), glass);
        // صندوق البيك أب المفتوح
        Box(carBody, "bedFloor", new Vector3(0, 1.02f, -1.55f), new Vector3(1.9f, 0.1f, 2.3f), beige);
        Box(carBody, "bedL", new Vector3(-0.95f, 1.35f, -1.55f), new Vector3(0.1f, 0.7f, 2.3f), beige);
        Box(carBody, "bedR", new Vector3(0.95f, 1.35f, -1.55f), new Vector3(0.1f, 0.7f, 2.3f), beige);
        Box(carBody, "tailgate", new Vector3(0, 1.35f, -2.68f), new Vector3(1.95f, 0.7f, 0.1f), beige);
        // قوس الحماية والزخرفة الحمراء والصدامات
        Box(carBody, "rollbarL", new Vector3(-0.9f, 1.75f, -0.45f), new Vector3(0.09f, 1.0f, 0.09f), dark);
        Box(carBody, "rollbarR", new Vector3(0.9f, 1.75f, -0.45f), new Vector3(0.09f, 1.0f, 0.09f), dark);
        Box(carBody, "rollbarTop", new Vector3(0, 2.22f, -0.45f), new Vector3(1.9f, 0.09f, 0.09f), dark);
        Box(carBody, "stripeL", new Vector3(-0.99f, 0.95f, 0.2f), new Vector3(0.03f, 0.16f, 3.4f), stripe);
        Box(carBody, "stripeR", new Vector3(0.99f, 0.95f, 0.2f), new Vector3(0.03f, 0.16f, 3.4f), stripe);
        Box(carBody, "bumperF", new Vector3(0, 0.55f, 2.72f), new Vector3(2.0f, 0.35f, 0.18f), dark);
        Box(carBody, "bumperR", new Vector3(0, 0.55f, -2.72f), new Vector3(2.0f, 0.35f, 0.18f), dark);
        Box(carBody, "grille", new Vector3(0, 0.95f, 2.66f), new Vector3(1.5f, 0.45f, 0.08f), dark);

        var col = car.AddComponent<BoxCollider>();
        col.size = new Vector3(1.9f, 1.1f, 5.2f);
        col.center = new Vector3(0, 0.85f, 0);

        wheels = new WheelCollider[4];
        wheelMeshes = new Transform[4];
        Vector3[] wp = {
            new Vector3(-0.85f, 0.42f, 1.59f), new Vector3(0.85f, 0.42f, 1.59f),
            new Vector3(-0.85f, 0.42f, -1.59f), new Vector3(0.85f, 0.42f, -1.59f) };
        string[] wn = { "wheel_FL", "wheel_FR", "wheel_RL", "wheel_RR" };
        for (int i = 0; i < 4; i++)
        {
            var wgo = new GameObject(wn[i]);
            wgo.transform.SetParent(carBody, false);
            wgo.transform.localPosition = wp[i];
            var wc = wgo.AddComponent<WheelCollider>();
            wc.radius = 0.42f;
            wc.suspensionDistance = 0.28f;
            var spring = wc.suspensionSpring;
            spring.spring = 42000f; spring.damper = 4200f; spring.targetPosition = 0.5f;
            wc.suspensionSpring = spring;
            wheels[i] = wc;

            var tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tire.name = wn[i] + "_mesh";
            tire.transform.SetParent(carBody, false);
            tire.transform.localScale = new Vector3(0.84f, 0.16f, 0.84f);
            tire.GetComponent<MeshRenderer>().material = Mat(new Color(0.08f, 0.08f, 0.09f));
            Destroy(tire.GetComponent<Collider>());
            wheelMeshes[i] = tire.transform;
        }
    }

    // ---------- الواجهة والتحكم اللمسي ----------
    private void BuildUi()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
        var canvas = new GameObject("Canvas").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.gameObject.AddComponent<CanvasScaler>();
        canvas.gameObject.AddComponent<GraphicRaycaster>();

        hudText = MakeText(canvas.transform, "", 30, new Vector2(0.5f, 0.93f));
        MakeButton(canvas.transform, "<", new Vector2(0.07f, 0.16f),
            v => steerInput = v ? -1f : 0f);
        MakeButton(canvas.transform, ">", new Vector2(0.19f, 0.16f),
            v => steerInput = v ? 1f : 0f);
        MakeButton(canvas.transform, "GAS", new Vector2(0.90f, 0.16f),
            v => throttle = v ? 1f : 0f);
        MakeButton(canvas.transform, "BRAKE", new Vector2(0.78f, 0.16f),
            v => brake = v ? 1f : 0f);
        MakeButton(canvas.transform, "CAM", new Vector2(0.93f, 0.90f),
            v => { if (v) cockpit = !cockpit; });
        MakeButton(canvas.transform, "ROAD", new Vector2(0.07f, 0.90f),
            v => { if (v) ResetToRoad(); });
    }

    private Text MakeText(Transform parent, string text, int size, Vector2 anchor)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.text = text; t.fontSize = size; t.color = Color.white;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.alignment = TextAnchor.MiddleCenter;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(900, 60);
        var sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.7f);
        return t;
    }

    private void MakeButton(Transform parent, string label, Vector2 anchor,
        System.Action<bool> onPress)
    {
        var go = new GameObject(label);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.1f, 0.12f, 0.16f, 0.55f);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(120, 120);
        var txt = MakeText(go.transform, label, 26, new Vector2(0.5f, 0.5f));
        txt.rectTransform.sizeDelta = new Vector2(120, 120);
        var trigger = go.AddComponent<EventTrigger>();
        var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        down.callback.AddListener(_ => onPress(true));
        var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        up.callback.AddListener(_ => onPress(false));
        trigger.triggers.Add(down);
        trigger.triggers.Add(up);
    }

    // ---------- المهام ----------
    private void StartMission(int m)
    {
        mission = m; checkpoint = 0;
        checkpoints = new Vector3[6];
        for (int i = 0; i < 6; i++)
        {
            float z = 90f + i * 110f + m * 15f;
            checkpoints[i] = new Vector3(RoadX(z), RoadY(z) + 2f, z);
            var flag = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            flag.name = "Checkpoint" + i;
            flag.transform.position = checkpoints[i];
            flag.transform.localScale = new Vector3(0.25f, 4f, 0.25f);
            flag.GetComponent<MeshRenderer>().material =
                Mat(new Color(0.15f, 0.75f, 0.35f));
            Destroy(flag.GetComponent<Collider>());
        }
        ResetToRoad();
    }

    private void ResetToRoad()
    {
        float z = Mathf.Max(0f, carBody.position.z - 6f);
        carBody.position = new Vector3(RoadX(z), RoadY(z) + 1.4f, z);
        carBody.rotation = Quaternion.identity;
        carRb.linearVelocity = Vector3.zero;
        carRb.angularVelocity = Vector3.zero;
    }

    private void FixedUpdate()
    {
        float steer = steerInput + Input.GetAxis("Horizontal");
        float gas = throttle - brake + Input.GetAxis("Vertical");
        float speed = carRb.linearVelocity.magnitude * 3.6f;
        float steerAngle = Mathf.Clamp(steer, -1f, 1f) * Mathf.Lerp(32f, 12f, speed / 110f);
        wheels[0].steerAngle = steerAngle;
        wheels[1].steerAngle = steerAngle;
        float torque = gas * 2600f;
        for (int i = 0; i < 4; i++)
        {
            wheels[i].motorTorque = torque;
            wheels[i].brakeTorque = brake > 0 && gas >= 0 ? 3200f : 0f;
            Vector3 p; Quaternion q;
            wheels[i].GetWorldPose(out p, out q);
            wheelMeshes[i].position = p;
            wheelMeshes[i].rotation = q * Quaternion.Euler(0, 0, 90f);
        }
        // مقاومة هواء وثبات
        carRb.AddForce(-carRb.linearVelocity * 22f);
    }

    private void Update()
    {
        if (checkpoint < checkpoints.Length &&
            Vector3.Distance(carBody.position, checkpoints[checkpoint]) < 9f)
        {
            checkpoint++;
            if (checkpoint >= checkpoints.Length)
            {
                if (mission < 4) StartMission(mission + 1);
                else hudText.text = "All missions complete. Well done!";
                return;
            }
        }
        float dist = checkpoint < checkpoints.Length
            ? Vector3.Distance(carBody.position, checkpoints[checkpoint]) : 0f;
        hudText.text = missionNames[mission] + "   " + (checkpoint + 1) + "/6   "
            + (int)dist + " m   " + (int)(carRb.linearVelocity.magnitude * 3.6f) + " km/h";
    }

    private void LateUpdate()
    {
        if (cockpit)
        {
            Vector3 eye = carBody.TransformPoint(new Vector3(-0.42f, 1.72f, 0.35f));
            cam.transform.position = eye;
            cam.transform.rotation = carBody.rotation;
        }
        else
        {
            Vector3 target = carBody.position + Vector3.up * 2.2f;
            Vector3 wanted = carBody.position - carBody.forward * 10.5f + Vector3.up * 4.2f;
            float groundY = Height(wanted.x, wanted.z) + 1.2f;
            if (wanted.y < groundY) wanted.y = groundY;
            cam.transform.position = Vector3.Lerp(cam.transform.position, wanted,
                1f - Mathf.Exp(-4.5f * Time.deltaTime));
            cam.transform.LookAt(target);
        }
    }
}
