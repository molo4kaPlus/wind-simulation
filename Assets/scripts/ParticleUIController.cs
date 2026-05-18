using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ParticleUIController : MonoBehaviour
{
    [Header("References")]
    public ParticleGenerator generator;
    public ParticleSliceRenderer sliceRenderer;
    public SimpleSDFBaker sdfBaker;

    [Header("Status")]
    public TMP_Text fpsText;
    public TMP_Text particleText;
    public TMP_Text sdfText;

    [Header("Controls")]
    public TMP_InputField particleCountInput;
    public Slider particleSizeSlider;
    public Slider interactionRadiusSlider;
    public Slider interactionStrengthSlider;
    public Slider slicePositionSlider;
    public Slider sliceThicknessSlider;

    [Header("Preview")]
    public RawImage slicePreview;

    [Header("Buttons")]
    public Button bakeButton;

    void Start()
    {
        if (generator == null)
            generator = FindObjectOfType<ParticleGenerator>();

        if (sliceRenderer == null)
            sliceRenderer = FindObjectOfType<ParticleSliceRenderer>();

        if (sdfBaker == null)
            sdfBaker = FindObjectOfType<SimpleSDFBaker>();

        if (generator != null)
        {
            particleCountInput.text = generator.particleCount.ToString();

            particleSizeSlider.value = generator.particleSize;
            interactionRadiusSlider.value = generator.interactionRadius;
            interactionStrengthSlider.value = generator.interactionStrength;
        }

        if (sliceRenderer != null)
        {
            slicePositionSlider.value = sliceRenderer.slicePosition;
            sliceThicknessSlider.value = sliceRenderer.sliceThickness;
        }

        particleCountInput.onEndEdit.AddListener(OnParticleCountChanged);

        particleSizeSlider.onValueChanged.AddListener(v =>
            generator.particleSize = v);

        interactionRadiusSlider.onValueChanged.AddListener(v =>
            generator.interactionRadius = v);

        interactionStrengthSlider.onValueChanged.AddListener(v =>
            generator.interactionStrength = v);

        slicePositionSlider.onValueChanged.AddListener(v =>
            sliceRenderer.slicePosition = v);

        sliceThicknessSlider.onValueChanged.AddListener(v =>
            sliceRenderer.sliceThickness = v);

        bakeButton.onClick.AddListener(() =>
        {
            if (sdfBaker != null)
                sdfBaker.BakeSDF();
        });
    }

    void Update()
    {
        if (generator == null)
            return;

        fpsText.text = $"FPS {1f / Time.deltaTime:0}";
        particleText.text = $"Particles {generator.particleCount}";
        sdfText.text = generator.sdfTexture != null ? "SDF Loaded" : "SDF Missing";

        if (sliceRenderer != null &&
            sliceRenderer.sliceTexture != null &&
            slicePreview != null)
        {
            slicePreview.texture = sliceRenderer.sliceTexture;
        }
    }

    void OnParticleCountChanged(string value)
    {
        if (int.TryParse(value, out int count))
        {
            generator.particleCount = Mathf.Max(1, count);
        }
    }
}