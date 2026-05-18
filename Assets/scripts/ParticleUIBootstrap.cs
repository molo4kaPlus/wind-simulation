using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ParticleRuntimeUI : MonoBehaviour
{
    ParticleGenerator generator;
    ParticlePressureSlice slice;
    SimpleSDFBaker baker;

    Text fpsText;
    Text particleText;
    Text sdfText;

    InputField particleCountInput;

    Slider particleSizeSlider;
    Slider interactionRadiusSlider;
    Slider interactionStrengthSlider;
    Slider slicePositionSlider;
    Slider sliceThicknessSlider;

    Button axisXButton;
    Button axisYButton;
    Button axisZButton;
    Button simpleDotsButton;
    Text simpleDotsButtonText;
    bool useSimpleDots = false;
    public Material simpleDotsMaterial;
    Material originalParticleMaterial;
    RectTransform objectListRoot;

    Button drawAllObjectsButton;
    Text drawAllObjectsText;
    bool drawAllObjects = true;

    readonly List<GameObject> sourceObjects = new List<GameObject>();

    readonly Dictionary<GameObject, bool> objectEnabled = new Dictionary<GameObject, bool>();
    readonly Dictionary<GameObject, bool> objectExpanded = new Dictionary<GameObject, bool>();
    readonly HashSet<GameObject> runtimeInstances = new HashSet<GameObject>();
    const float TopBarHeight = 42f;
    const float LeftPanelWidth = 320f;
    const float RightPanelWidth = 320f;

    Dropdown availableObjectsDropdown;
    Button addObjectButton;

    public List<GameObject> availableObjects = new List<GameObject>();

    void Start()
    {
        generator = FindObjectOfType<ParticleGenerator>();
        slice = FindObjectOfType<ParticlePressureSlice>();
        baker = FindObjectOfType<SimpleSDFBaker>();

        if (generator == null || slice == null)
        {
            Debug.LogError("ParticleRuntimeUI: ParticleGenerator or ParticlePressureSlice not found.");
            enabled = false;
            return;
        }

        originalParticleMaterial = generator.particleMaterial;

        if (baker != null && baker.innerObjects != null)
        {
            sourceObjects.Clear();

            foreach (var obj in baker.innerObjects)
            {
                if (obj == null)
                    continue;

                sourceObjects.Add(obj);
                objectEnabled[obj] = true;
                objectExpanded[obj] = false;
            }
        }

        CreateUI();
        BindInitialValues();
        ConfigureSliceRange();
    }

    void Update()
    {
        if (fpsText != null)
            fpsText.text = "FPS " + (1f / Mathf.Max(Time.deltaTime, 0.00001f)).ToString("0");

        if (particleText != null)
            particleText.text = "Particles " + generator.particleCount;

        if (sdfText != null)
            sdfText.text = generator.sdfTexture != null ? "SDF Loaded" : "SDF Missing";
    }

    void CreateUI()
    {
        if (GameObject.Find("Canvas") != null)
            return;

        CreateEventSystem();

        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        var root = canvasGO.transform;

        CreateStatusBar(root);
        CreateLeftPanel(root);
        CreateRightPanel(root);
    }

    void CreateEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
            return;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    void CreateStatusBar(Transform parent)
    {
        var go = CreatePanel("StatusBar", parent, new Color(0.12f, 0.12f, 0.12f));

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(0, -TopBarHeight);
        rt.offsetMax = Vector2.zero;

        fpsText = CreateText("FPS", go.transform, new Vector2(20, -10));
        particleText = CreateText("Particles", go.transform, new Vector2(140, -10));
        sdfText = CreateText("SDF", go.transform, new Vector2(320, -10));
    }

    void CreateLeftPanel(Transform parent)
    {
        var go = CreatePanel("LeftPanel", parent, new Color(0.10f, 0.10f, 0.10f));

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 0);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(0, -TopBarHeight);
        rt.sizeDelta = new Vector2(LeftPanelWidth, -TopBarHeight);

        float y = -40f;

        CreateText("Particle Count", go.transform, new Vector2(20, y));
        particleCountInput = CreateInput(go.transform, new Vector2(20, y - 28));

        y -= 80f;

        particleSizeSlider = CreateLabeledSlider(go.transform, "Particle Size", ref y, 0.01f, 1f);
        interactionRadiusSlider = CreateLabeledSlider(go.transform, "Interaction Radius", ref y, 0.4f, 1f);
        interactionStrengthSlider = CreateLabeledSlider(go.transform, "Interaction Strength", ref y, 20f, 100f);

        CreateText("Slice Axis", go.transform, new Vector2(20, y));

        axisXButton = CreateButton("X", go.transform, new Vector2(20, y - 32));
        axisYButton = CreateButton("Y", go.transform, new Vector2(80, y - 32));
        axisZButton = CreateButton("Z", go.transform, new Vector2(140, y - 32));

        axisXButton.GetComponent<RectTransform>().sizeDelta = new Vector2(48, 28);
        axisYButton.GetComponent<RectTransform>().sizeDelta = new Vector2(48, 28);
        axisZButton.GetComponent<RectTransform>().sizeDelta = new Vector2(48, 28);

        axisXButton.onClick.AddListener(() => SetAxis(ParticlePressureSlice.SliceAxis.X));
        axisYButton.onClick.AddListener(() => SetAxis(ParticlePressureSlice.SliceAxis.Y));
        axisZButton.onClick.AddListener(() => SetAxis(ParticlePressureSlice.SliceAxis.Z));

        y -= 90f;

        slicePositionSlider = CreateLabeledSlider(go.transform, "Slice Position", ref y, -1f, 1f);
        sliceThicknessSlider = CreateLabeledSlider(go.transform, "Slice Thickness", ref y, 0.01f, 0.5f);

        var bake = CreateButton("Bake SDF", go.transform, new Vector2(20, y - 20));

        bake.onClick.AddListener(() =>
        {
            if (baker != null)
            {
                baker.BakeSDF();
                BuildObjectList();
            }
        });

        var saveSlice = CreateButton("Save Slice", go.transform, new Vector2(140, y - 20));

        saveSlice.onClick.AddListener(() =>
        {
            if (slice != null)
                slice.SaveRenderedSlicePNG();
        });

        particleCountInput.onEndEdit.AddListener(OnParticleCountChanged);

        particleSizeSlider.onValueChanged.AddListener(v => generator.particleSize = v);
        interactionRadiusSlider.onValueChanged.AddListener(v => generator.interactionRadius = v);
        interactionStrengthSlider.onValueChanged.AddListener(v => generator.interactionStrength = v);

        slicePositionSlider.onValueChanged.AddListener(v => slice.slicePosition = v);
        sliceThicknessSlider.onValueChanged.AddListener(v => slice.sliceThickness = v);

        simpleDotsButton = CreateButton("", go.transform, Vector2.zero);
        simpleDotsButtonText = simpleDotsButton.GetComponentInChildren<Text>();

        var srt = simpleDotsButton.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0, 0);
        srt.anchorMax = new Vector2(0, 0);
        srt.pivot = new Vector2(0, 0);
        srt.anchoredPosition = new Vector2(16, 16);
        srt.sizeDelta = new Vector2(220, 30);

        simpleDotsButton.onClick.AddListener(ToggleSimpleDots);

        RefreshSimpleDotsButton();
    }
    void ToggleSimpleDots()
    {
        useSimpleDots = !useSimpleDots;
        SetParticleMaterialMode();
        RefreshSimpleDotsButton();
    }

    void SetParticleMaterialMode()
    {
        if (generator == null)
            return;

        if (useSimpleDots)
        {
            if (simpleDotsMaterial != null)
                generator.particleMaterial = simpleDotsMaterial;
        }
        else
        {
            generator.particleMaterial = originalParticleMaterial;
        }
    }

    void RefreshSimpleDotsButton()
    {
        if (simpleDotsButtonText == null)
            return;

        simpleDotsButtonText.text = useSimpleDots
            ? "Simple Dots: ON"
            : "Simple Dots: OFF";
    }
    void CreateRightPanel(Transform parent)
    {
        var go = CreatePanel("RightPanel", parent, new Color(0.10f, 0.10f, 0.10f));

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1, 0);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(1, 1);
        rt.anchoredPosition = new Vector2(0, -TopBarHeight);
        rt.sizeDelta = new Vector2(RightPanelWidth, -TopBarHeight);

        CreateText("Objects", go.transform, new Vector2(16, -18));

        drawAllObjectsButton = CreateButton("", go.transform, new Vector2(16, -48));
        drawAllObjectsButton.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 28);

        drawAllObjectsText = drawAllObjectsButton.GetComponentInChildren<Text>();
        drawAllObjectsButton.onClick.AddListener(ToggleDrawAllObjects);

        RefreshDrawAllObjectsButton();

        availableObjectsDropdown = CreateDropdown(go.transform, new Vector2(16, -88));
        availableObjectsDropdown.GetComponent<RectTransform>().sizeDelta = new Vector2(180, 28);

        addObjectButton = CreateButton("+ Add Object", go.transform, new Vector2(204, -88));
        addObjectButton.GetComponent<RectTransform>().sizeDelta = new Vector2(100, 28);
        addObjectButton.onClick.AddListener(AddSelectedObject);

        RefreshAvailableObjectsDropdown();

        var list = new GameObject("ObjectList");
        list.transform.SetParent(go.transform, false);

        objectListRoot = list.AddComponent<RectTransform>();
        objectListRoot.anchorMin = new Vector2(0, 1);
        objectListRoot.anchorMax = new Vector2(1, 1);
        objectListRoot.pivot = new Vector2(0.5f, 1f);
        objectListRoot.anchoredPosition = new Vector2(0, -128);
        objectListRoot.sizeDelta = new Vector2(-16, 0);

        BuildObjectList();

        var cam = FindObjectOfType<OrbitCameraController>();

        var axisX = CreateButton("X", go.transform, Vector2.zero);
        var axisY = CreateButton("Y", go.transform, Vector2.zero);
        var axisZ = CreateButton("Z", go.transform, Vector2.zero);

        axisX.GetComponent<RectTransform>().sizeDelta = new Vector2(42, 26);
        axisY.GetComponent<RectTransform>().sizeDelta = new Vector2(42, 26);
        axisZ.GetComponent<RectTransform>().sizeDelta = new Vector2(42, 26);

        axisX.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0);
        axisX.GetComponent<RectTransform>().anchorMax = new Vector2(0, 0);
        axisX.GetComponent<RectTransform>().pivot = new Vector2(0, 0);
        axisX.GetComponent<RectTransform>().anchoredPosition = new Vector2(16, 40);

        axisY.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0);
        axisY.GetComponent<RectTransform>().anchorMax = new Vector2(0, 0);
        axisY.GetComponent<RectTransform>().pivot = new Vector2(0, 0);
        axisY.GetComponent<RectTransform>().anchoredPosition = new Vector2(72, 40);

        axisZ.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0);
        axisZ.GetComponent<RectTransform>().anchorMax = new Vector2(0, 0);
        axisZ.GetComponent<RectTransform>().pivot = new Vector2(0, 0);
        axisZ.GetComponent<RectTransform>().anchoredPosition = new Vector2(128, 40);

        if (cam != null)
        {
            axisX.onClick.AddListener(cam.ViewAxisX);
            axisY.onClick.AddListener(cam.ViewAxisY);
            axisZ.onClick.AddListener(cam.ViewAxisZ);
        }

        var label = CreateText("Focus camera on axis", go.transform, Vector2.zero);
        var lrt = label.rectTransform;
        lrt.anchorMin = new Vector2(0, 0);
        lrt.anchorMax = new Vector2(0, 0);
        lrt.pivot = new Vector2(0, 0);
        lrt.anchoredPosition = new Vector2(16, 72);
    }

    void BuildObjectList()
    {
        if (objectListRoot == null)
            return;

        for (int i = objectListRoot.childCount - 1; i >= 0; --i)
            Destroy(objectListRoot.GetChild(i).gameObject);

        float y = 0f;

        foreach (var obj in sourceObjects)
        {
            if (obj == null)
                continue;

            y = CreateObjectInspector(obj, y);
            y -= 8f;
        }
    }

    float CreateObjectInspector(GameObject obj, float y)
    {
        var header = new GameObject(obj.name);
        header.transform.SetParent(objectListRoot, false);

        var rt = header.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(12, y);
        rt.sizeDelta = new Vector2(-24, 22);

        var toggle = CreateToggle("", header.transform, Vector2.zero);

        var toggleRT = toggle.GetComponent<RectTransform>();
        toggleRT.anchorMin = new Vector2(0, 0.5f);
        toggleRT.anchorMax = new Vector2(0, 0.5f);
        toggleRT.pivot = new Vector2(0, 0.5f);
        toggleRT.anchoredPosition = new Vector2(0, 0);
        toggleRT.sizeDelta = new Vector2(18, 18);

        toggle.isOn = objectEnabled[obj];

        toggle.onValueChanged.AddListener(v =>
        {
            objectEnabled[obj] = v;

            var renderers = obj.GetComponentsInChildren<Renderer>(true);

            foreach (var r in renderers)
                r.enabled = v;

            RebuildBakerList();
        });

        var fold = CreateButton(objectExpanded[obj] ? "▼" : "▶", header.transform, Vector2.zero);

        var foldRT = fold.GetComponent<RectTransform>();
        foldRT.anchorMin = new Vector2(0, 0.5f);
        foldRT.anchorMax = new Vector2(0, 0.5f);
        foldRT.pivot = new Vector2(0, 0.5f);
        foldRT.anchoredPosition = new Vector2(26, 0);
        foldRT.sizeDelta = new Vector2(22, 22);

        fold.onClick.AddListener(() =>
        {
            objectExpanded[obj] = !objectExpanded[obj];
            BuildObjectList();
        });

        var remove = CreateButton("×", header.transform, Vector2.zero);

        var removeRT = remove.GetComponent<RectTransform>();
        removeRT.anchorMin = new Vector2(1, 0.5f);
        removeRT.anchorMax = new Vector2(1, 0.5f);
        removeRT.pivot = new Vector2(1, 0.5f);
        removeRT.anchoredPosition = new Vector2(0, 0);
        removeRT.sizeDelta = new Vector2(22, 22);

        remove.onClick.AddListener(() =>
        {
            RemoveObject(obj);
        });

        var label = CreateText(obj.name, header.transform, Vector2.zero);
        label.fontSize = 14;
        label.raycastTarget = false;

        var labelRT = label.rectTransform;
        labelRT.anchorMin = new Vector2(0, 0.5f);
        labelRT.anchorMax = new Vector2(1, 0.5f);
        labelRT.pivot = new Vector2(0, 0.5f);
        labelRT.anchoredPosition = new Vector2(56, 0);
        labelRT.sizeDelta = new Vector2(-82, 18);

        y -= 26f;

        if (!objectExpanded[obj])
            return y;

        y = CreateVector3Sliders(
            objectListRoot,
            "Position",
            () => obj.transform.localPosition,
            v => obj.transform.localPosition = v,
            GetPositionMin(),
            GetPositionMax(),
            y
        );

        y = CreateVector3Sliders(
            objectListRoot,
            "Rotation",
            () => obj.transform.localEulerAngles,
            v => obj.transform.localEulerAngles = v,
            new Vector3(-180f, -180f, -180f),
            new Vector3(180f, 180f, 180f),
            y
        );

        y = CreateVector3Sliders(
            objectListRoot,
            "Scale",
            () => obj.transform.localScale,
            v => obj.transform.localScale = v,
            new Vector3(0.05f, 0.05f, 0.05f),
            new Vector3(5f, 5f, 5f),
            y
        );

        return y;
    }

    float CreateVector3Sliders(
        Transform parent,
        string label,
        System.Func<Vector3> getter,
        System.Action<Vector3> setter,
        Vector3 min,
        Vector3 max,
        float y)
    {
        CreateText(label, parent, new Vector2(18, y));
        y -= 20f;

        CreateAxisSlider(parent, "X", getter, setter, min.x, max.x, 0, ref y);
        CreateAxisSlider(parent, "Y", getter, setter, min.y, max.y, 1, ref y);
        CreateAxisSlider(parent, "Z", getter, setter, min.z, max.z, 2, ref y);

        y -= 4f;
        return y;
    }

    void CreateAxisSlider(
        Transform parent,
        string axis,
        System.Func<Vector3> getter,
        System.Action<Vector3> setter,
        float min,
        float max,
        int index,
        ref float y)
    {
        CreateText(axis, parent, new Vector2(22, y));

        Vector3 current = getter();

        var slider = CreateSlider(parent, new Vector2(42, y + 4), min, max);
        slider.GetComponent<RectTransform>().sizeDelta = new Vector2(170, 16);

        var valueText = CreateText(current[index].ToString("0.00"), parent, new Vector2(220, y));
        valueText.fontSize = 12;

        slider.value = current[index];

        slider.onValueChanged.AddListener(v =>
        {
            Vector3 live = getter();
            live[index] = v;
            setter(live);
            valueText.text = v.ToString("0.00");
        });

        y -= 22f;
    }

    void RebuildBakerList()
    {
        if (baker == null)
            return;

        baker.innerObjects.Clear();

        foreach (var obj in sourceObjects)
        {
            if (obj == null)
                continue;

            if (objectEnabled.ContainsKey(obj) && objectEnabled[obj])
                baker.innerObjects.Add(obj);
        }
    }

    void ToggleDrawAllObjects()
    {
        drawAllObjects = !drawAllObjects;

        foreach (var obj in sourceObjects)
        {
            if (obj == null)
                continue;

            objectEnabled[obj] = drawAllObjects;

            var renderers = obj.GetComponentsInChildren<Renderer>(true);

            foreach (var r in renderers)
                r.enabled = drawAllObjects;
        }

        RebuildBakerList();
        RefreshDrawAllObjectsButton();
        BuildObjectList();
    }

    void RefreshDrawAllObjectsButton()
    {
        if (drawAllObjectsText == null)
            return;

        drawAllObjectsText.text = drawAllObjects
            ? "Draw All Objects: ON"
            : "Draw All Objects: OFF";
    }

    Vector3 GetPositionMin()
    {
        Vector3 center = generator.SimulationCenter;
        Vector3 size = generator.SimulationSize * 0.5f;
        return center - size;
    }

    Vector3 GetPositionMax()
    {
        Vector3 center = generator.SimulationCenter;
        Vector3 size = generator.SimulationSize * 0.5f;
        return center + size;
    }

    void BindInitialValues()
    {
        particleCountInput.text = generator.particleCount.ToString();

        particleSizeSlider.value = generator.particleSize;
        interactionRadiusSlider.value = generator.interactionRadius;
        interactionStrengthSlider.value = generator.interactionStrength;

        sliceThicknessSlider.value = slice.sliceThickness;
    }

    void ConfigureSliceRange()
    {
        Vector3 center = generator.SimulationCenter;
        Vector3 size = generator.SimulationSize;

        float min = 0f;
        float max = 0f;
        float value = 0f;

        switch (slice.sliceAxis)
        {
            case ParticlePressureSlice.SliceAxis.X:
                min = center.x - size.x * 0.5f;
                max = center.x + size.x * 0.5f;
                value = center.x;
                break;

            case ParticlePressureSlice.SliceAxis.Y:
                min = center.y - size.y * 0.5f;
                max = center.y + size.y * 0.5f;
                value = center.y;
                break;

            case ParticlePressureSlice.SliceAxis.Z:
                min = center.z - size.z * 0.5f;
                max = center.z + size.z * 0.5f;
                value = center.z;
                break;
        }

        slicePositionSlider.minValue = min;
        slicePositionSlider.maxValue = max;

        slice.slicePosition = value;
        slicePositionSlider.value = value;

        slice.BuildSliceGPU();
    }

    void OnParticleCountChanged(string value)
    {
        if (!int.TryParse(value, out int count))
            return;

        generator.particleCount = Mathf.Max(1, count);
    }

    void SetAxis(ParticlePressureSlice.SliceAxis axis)
    {
        slice.sliceAxis = axis;
        ConfigureSliceRange();
    }

    GameObject CreatePanel(string name, Transform parent, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var img = go.AddComponent<Image>();
        img.color = color;

        return go;
    }

    Text CreateText(string value, Transform parent, Vector2 pos)
    {
        var go = new GameObject(value);
        go.transform.SetParent(parent, false);

        var text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 16;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;

        var rt = text.rectTransform;
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(240, 24);

        return text;
    }

    InputField CreateInput(Transform parent, Vector2 pos)
    {
        var go = new GameObject("Input");
        go.transform.SetParent(parent, false);

        var image = go.AddComponent<Image>();
        image.color = new Color(0.18f, 0.18f, 0.18f);

        var input = go.AddComponent<InputField>();

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(120, 28);

        var textGO = new GameObject("Text");
        textGO.transform.SetParent(go.transform, false);

        var text = textGO.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleLeft;

        var trt = text.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(8, 0);
        trt.offsetMax = new Vector2(-8, 0);

        input.textComponent = text;

        return input;
    }

    Slider CreateLabeledSlider(Transform parent, string label, ref float y, float min, float max)
    {
        CreateText(label, parent, new Vector2(20, y));
        y -= 26f;

        var slider = CreateSlider(parent, new Vector2(20, y), min, max);
        y -= 54f;

        return slider;
    }

    Slider CreateSlider(Transform parent, Vector2 pos, float min, float max)
    {
        var go = new GameObject("Slider");
        go.transform.SetParent(parent, false);

        var slider = go.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(220, 20);

        var bg = new GameObject("Background");
        bg.transform.SetParent(go.transform, false);
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.18f, 0.18f, 0.18f);

        var fill = new GameObject("Fill");
        fill.transform.SetParent(go.transform, false);
        var fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.35f, 0.35f, 0.35f);

        var handle = new GameObject("Handle");
        handle.transform.SetParent(go.transform, false);
        var handleImg = handle.AddComponent<Image>();
        handleImg.color = Color.white;

        Stretch(bg.GetComponent<RectTransform>());
        Stretch(fill.GetComponent<RectTransform>());

        var hrt = handle.GetComponent<RectTransform>();
        hrt.sizeDelta = new Vector2(14, 20);

        slider.targetGraphic = handleImg;
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = handle.GetComponent<RectTransform>();

        return slider;
    }

    Button CreateButton(string title, Transform parent, Vector2 pos)
    {
        var go = new GameObject(title);
        go.transform.SetParent(parent, false);

        var img = go.AddComponent<Image>();
        img.color = new Color(0.22f, 0.22f, 0.22f);

        var button = go.AddComponent<Button>();

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(160, 34);

        var text = CreateText(title, go.transform, Vector2.zero);
        text.alignment = TextAnchor.MiddleCenter;

        var tr = text.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.pivot = new Vector2(0.5f, 0.5f);
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        return button;
    }

    void AddSelectedObject()
    {
        if (availableObjectsDropdown == null)
            return;

        var candidates = new List<GameObject>();

        foreach (var obj in availableObjects)
        {
            if (obj == null)
                continue;

            candidates.Add(obj);
        }

        if (candidates.Count == 0)
            return;

        int index = Mathf.Clamp(
            availableObjectsDropdown.value,
            0,
            candidates.Count - 1
        );

        var prefab = candidates[index];

        if (prefab == null)
            return;

        var instance = Instantiate(prefab);

        instance.name = prefab.name;
        instance.transform.position = generator.SimulationCenter;
        instance.transform.rotation = Quaternion.identity;

        sourceObjects.Add(instance);
        objectEnabled[instance] = true;
        objectExpanded[instance] = false;
        runtimeInstances.Add(instance);

        if (baker != null)
        {
            if (baker.innerObjects == null)
                baker.innerObjects = new List<GameObject>();

            baker.innerObjects.Add(instance);
        }

        BuildObjectList();
    }
        
    Dropdown CreateDropdown(Transform parent, Vector2 pos)
    {
        var go = new GameObject("Dropdown");
        go.transform.SetParent(parent, false);

        var image = go.AddComponent<Image>();
        image.color = new Color(0.18f, 0.18f, 0.18f);

        var dropdown = go.AddComponent<Dropdown>();

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(180, 28);

        var labelGO = new GameObject("Label");
        labelGO.transform.SetParent(go.transform, false);

        var label = labelGO.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleLeft;

        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(8, 0);
        lrt.offsetMax = new Vector2(-24, 0);

        dropdown.captionText = label;

        var templateGO = new GameObject("Template");
        templateGO.transform.SetParent(go.transform, false);
        templateGO.SetActive(false);

        var templateImage = templateGO.AddComponent<Image>();
        templateImage.color = new Color(0.14f, 0.14f, 0.14f);

        var scrollRect = templateGO.AddComponent<ScrollRect>();

        var trt = templateGO.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0, 1);
        trt.anchorMax = new Vector2(1, 1);
        trt.pivot = new Vector2(0.5f, 1);
        trt.anchoredPosition = new Vector2(0, -28);
        trt.sizeDelta = new Vector2(0, 120);

        var viewportGO = new GameObject("Viewport");
        viewportGO.transform.SetParent(templateGO.transform, false);

        var viewportImage = viewportGO.AddComponent<Image>();
        viewportImage.color = new Color(0, 0, 0, 0.01f);
        viewportGO.AddComponent<Mask>().showMaskGraphic = false;

        var vrt = viewportGO.GetComponent<RectTransform>();
        Stretch(vrt);

        var contentGO = new GameObject("Content");
        contentGO.transform.SetParent(viewportGO.transform, false);

        var crt = contentGO.AddComponent<RectTransform>();
        crt.anchorMin = new Vector2(0, 1);
        crt.anchorMax = new Vector2(1, 1);
        crt.pivot = new Vector2(0.5f, 1);
        crt.anchoredPosition = Vector2.zero;
        crt.sizeDelta = new Vector2(0, 28);

        scrollRect.viewport = vrt;
        scrollRect.content = crt;
        scrollRect.horizontal = false;

        var itemGO = new GameObject("Item");
        itemGO.transform.SetParent(contentGO.transform, false);

        var itemToggle = itemGO.AddComponent<Toggle>();
        var itemImage = itemGO.AddComponent<Image>();
        itemImage.color = new Color(0.22f, 0.22f, 0.22f);

        var irt = itemGO.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0, 1);
        irt.anchorMax = new Vector2(1, 1);
        irt.pivot = new Vector2(0.5f, 1);
        irt.anchoredPosition = Vector2.zero;
        irt.sizeDelta = new Vector2(0, 28);

        var itemLabelGO = new GameObject("Item Label");
        itemLabelGO.transform.SetParent(itemGO.transform, false);

        var itemLabel = itemLabelGO.AddComponent<Text>();
        itemLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        itemLabel.color = Color.white;
        itemLabel.alignment = TextAnchor.MiddleLeft;

        var ilrt = itemLabel.rectTransform;
        ilrt.anchorMin = Vector2.zero;
        ilrt.anchorMax = Vector2.one;
        ilrt.offsetMin = new Vector2(8, 0);
        ilrt.offsetMax = new Vector2(-8, 0);

        itemToggle.targetGraphic = itemImage;

        dropdown.template = trt;
        dropdown.itemText = itemLabel;

        return dropdown;
    }

    Toggle CreateToggle(string label, Transform parent, Vector2 pos)
    {
        var root = new GameObject(label);
        root.transform.SetParent(parent, false);

        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(20, 20);

        var toggle = root.AddComponent<Toggle>();

        var bg = new GameObject("Background");
        bg.transform.SetParent(root.transform, false);

        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.18f, 0.18f, 0.18f);

        var bgRT = bg.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;

        var check = new GameObject("Checkmark");
        check.transform.SetParent(bg.transform, false);

        var checkImg = check.AddComponent<Image>();
        checkImg.color = Color.white;

        var checkRT = check.GetComponent<RectTransform>();
        checkRT.anchorMin = Vector2.zero;
        checkRT.anchorMax = Vector2.one;
        checkRT.offsetMin = new Vector2(3, 3);
        checkRT.offsetMax = new Vector2(-3, -3);

        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;

        return toggle;
    }

    void RefreshAvailableObjectsDropdown()
    {
        if (availableObjectsDropdown == null)
            return;

        availableObjectsDropdown.ClearOptions();

        var options = new List<string>();

        foreach (var obj in availableObjects)
        {
            if (obj == null)
                continue;

            if (sourceObjects.Contains(obj))
                continue;

            options.Add(obj.name);
        }

        if (options.Count == 0)
            options.Add("No objects");

        availableObjectsDropdown.AddOptions(options);
    }

    void RemoveObject(GameObject obj)
    {
        if (obj == null)
            return;

        sourceObjects.Remove(obj);
        objectEnabled.Remove(obj);
        objectExpanded.Remove(obj);

        if (baker != null)
            baker.innerObjects.Remove(obj);

        if (runtimeInstances.Contains(obj))
        {
            runtimeInstances.Remove(obj);
            Destroy(obj);
        }

        BuildObjectList();
        RefreshAvailableObjectsDropdown();
    }


    void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}