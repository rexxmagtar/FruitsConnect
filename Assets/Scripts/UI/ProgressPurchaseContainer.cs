using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

/// <summary>
/// UI container for displaying and purchasing upgrades
/// Shows power value, level, steps progress, and purchase button
/// </summary>
public class ProgressPurchaseContainer : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI powerText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI nextUpgradePowerImproveValue;
    [SerializeField] private Slider stepsProgressSlider;
    [SerializeField] private TextMeshProUGUI paramNameText;
    [SerializeField] private TextMeshProUGUI priceText;
    [SerializeField] private Button purchaseButton;
    
    [System.Serializable]
    public struct ImageDeactivationPair
    {
        public Image image;
        public Sprite deactivatedSprite;
    }
    
    [SerializeField] private List<ImageDeactivationPair> imagesToDeactivateWhenCantAfford;
    
    [Header("Display Format")]
    [SerializeField] private string powerFormat = "Power: {0}";
    [SerializeField] private string levelFormat = "Level {0}";
    [SerializeField] private string improveValueFormat = "+{0}";
    [SerializeField] private string priceFormat = "{0} coins";
    
    [Header("Audio")]
    [SerializeField] private AudioClip stepPurchaseSound;
    [SerializeField] private AudioClip levelPurchaseSound;
    [SerializeField] private AudioSource audioSource;
    
    [Header("Particle Effects")]
    [SerializeField] private ParticleSystem levelUpParticles;
    [SerializeField] private Sprite shinyCircleSprite;
    [SerializeField] private int shinyCircleCount = 12;
    [SerializeField] private float shinyCircleAnimationDuration = 1.2f;
    [SerializeField] private float shinyCircleMinSize = 0.4f;
    [SerializeField] private float shinyCircleMaxSize = 1.0f;
    [SerializeField] private RectTransform particleParent;
    
    [Header("Level Up Animation")]
    [SerializeField] private RectTransform containerRectTransform;
    [SerializeField] private CanvasGroup containerCanvasGroup;
    [SerializeField] private float levelUpScaleDuration = 0.5f;
    [SerializeField] private float levelUpFadeDuration = 0.3f;
    [SerializeField] private float levelUpScaleAmount = 1.2f;
    
    [Header("Animation Settings")]
    [SerializeField] private float sliderAnimationDuration = 0.5f;
    [SerializeField] private AnimationCurve sliderAnimationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    
    [Header("Visual Feedback")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color grayedOutColor = new Color(0.5f, 0.5f, 0.5f, 1f);
    
    private UpgradableParam currentParam;
    private Coroutine sliderAnimationCoroutine;
    private Color[] originalImageColors; // Store original colors for restoration
    private Sprite[] originalSprites; // Store original sprites for restoration
    private Coroutine levelUpAnimationCoroutine;
    
    private void Awake()
    {
        // Setup button click handler
        if (purchaseButton != null)
        {
            purchaseButton.onClick.AddListener(OnPurchaseButtonClick);
        }
        
        // Setup slider
        if (stepsProgressSlider != null)
        {
            stepsProgressSlider.minValue = 0f;
            stepsProgressSlider.maxValue = 4f;
        }
        
        // Get or add AudioSource
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
            }
        }
        
        // Initialize animation curve if not set
        if (sliderAnimationCurve == null || sliderAnimationCurve.keys.Length == 0)
        {
            sliderAnimationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        }
        
        // Store original visuals of images before any modifications
        StoreOriginalVisuals();
        
        // Setup container references if not assigned
        if (containerRectTransform == null)
        {
            containerRectTransform = GetComponent<RectTransform>();
        }
        
        if (containerCanvasGroup == null)
        {
            containerCanvasGroup = GetComponent<CanvasGroup>();
            if (containerCanvasGroup == null)
            {
                containerCanvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }
        
        // Setup particle parent if not assigned
        if (particleParent == null)
        {
            particleParent = containerRectTransform;
        }
    }
    
    /// <summary>
    /// Store the original colors and sprites of all images that will be deactivated
    /// This must be called before any modifications
    /// </summary>
    private void StoreOriginalVisuals()
    {
        if (imagesToDeactivateWhenCantAfford == null || imagesToDeactivateWhenCantAfford.Count == 0) return;
        
        originalImageColors = new Color[imagesToDeactivateWhenCantAfford.Count];
        originalSprites = new Sprite[imagesToDeactivateWhenCantAfford.Count];
        
        for (int i = 0; i < imagesToDeactivateWhenCantAfford.Count; i++)
        {
            if (imagesToDeactivateWhenCantAfford[i].image != null)
            {
                originalImageColors[i] = imagesToDeactivateWhenCantAfford[i].image.color;
                originalSprites[i] = imagesToDeactivateWhenCantAfford[i].image.sprite;
            }
        }
    }
    
    /// <summary>
    /// Initialize container with upgradable parameter
    /// </summary>
    public void Initialize(UpgradableParam param)
    {
        currentParam = param;
        UpdateDisplay();
    }
    
    /// <summary>
    /// Update all UI elements
    /// </summary>
    public void UpdateDisplay()
    {
        if (currentParam == null) return;
        
        // Update power text
        if (powerText != null)
        {
            powerText.text = string.Format(powerFormat, currentParam.PowerValue);
        }

        // Update power improvement text
        UpdatePowerImprovementText();
        
        // Update level text
        if (levelText != null)
        {
            levelText.text = string.Format(levelFormat, currentParam.Level);
        }
        
        // Update steps progress slider (without animation on initial display)
        if (stepsProgressSlider != null)
        {
            // Only set directly if not animating
            if (sliderAnimationCoroutine == null)
            {
                stepsProgressSlider.value = currentParam.CurrentLevelStep;
            }
        }
        
        // Update parameter name
        if (paramNameText != null && currentParam.Config != null)
        {
            paramNameText.text = currentParam.Config.ParamName;
        }
        
        // Update price text
        if (priceText != null)
        {
            int price = currentParam.GetUpgradePrice();
            priceText.text = string.Format(priceFormat, price);
        }
        
        // Update button interactability
        bool canAfford = currentParam.CanPurchaseUpgrade();
        if (purchaseButton != null)
        {
            purchaseButton.interactable = canAfford;
        }
        
        // Update image visuals based on affordability
        UpdateVisualState(canAfford);
    }
    
    /// <summary>
    /// Update image colors and sprites based on whether upgrade can be afforded
    /// </summary>
    private void UpdateVisualState(bool canAfford)
    {
        if (imagesToDeactivateWhenCantAfford == null || imagesToDeactivateWhenCantAfford.Count == 0) return;
        
        // Ensure original visuals are stored (safety check in case Awake wasn't called yet)
        if (originalImageColors == null || originalImageColors.Length != imagesToDeactivateWhenCantAfford.Count)
        {
            StoreOriginalVisuals();
        }
        
        Color targetColor = canAfford ? normalColor : grayedOutColor;
        
        for (int i = 0; i < imagesToDeactivateWhenCantAfford.Count; i++)
        {
            var pair = imagesToDeactivateWhenCantAfford[i];
            if (pair.image != null)
            {
                if (canAfford)
                {
                    // Restore original color and sprite
                    if (originalImageColors != null && i < originalImageColors.Length)
                    {
                        pair.image.color = originalImageColors[i];
                    }
                    if (originalSprites != null && i < originalSprites.Length)
                    {
                        pair.image.sprite = originalSprites[i];
                    }
                }
                else
                {
                    // Set grayed out color and deactivated sprite
                    pair.image.color = targetColor;
                    if (pair.deactivatedSprite != null)
                    {
                        pair.image.sprite = pair.deactivatedSprite;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Update the text showing the power increase for the next upgrade
    /// </summary>
    private void UpdatePowerImprovementText()
    {
        if (nextUpgradePowerImproveValue != null && currentParam != null)
        {
            int nextIncrement = currentParam.GetNextPowerIncrement();
            nextUpgradePowerImproveValue.text = string.Format(improveValueFormat, nextIncrement);
        }
    }
    
    /// <summary>
    /// Handle purchase button click
    /// </summary>
    private void OnPurchaseButtonClick()
    {
        MenuInterstitial.TryShow();

        if (currentParam == null)
        {
            Debug.LogWarning("ProgressPurchaseContainer: No parameter assigned!");
            return;
        }
        
        PlayerProgressController controller = PlayerProgressController.Instance;
        if (controller == null)
        {
            Debug.LogError("ProgressPurchaseContainer: PlayerProgressController not found!");
            return;
        }
        
        // Store current step to detect level completion
        int previousStep = currentParam.CurrentLevelStep;
        bool wasLevelCompletion = (previousStep == 3);
        
        // Attempt purchase
        bool success = controller.PurchaseUpgrade(currentParam);
        
        if (success)
        {
            // Refresh display after successful purchase with level completion flag
            RefreshAfterPurchase(wasLevelCompletion);
        }
        else
        {
            Debug.Log("ProgressPurchaseContainer: Purchase failed - not enough coins or other error");
            // Still update display to reflect button state
            UpdateDisplay();
        }
    }
    
    /// <summary>
    /// Refresh UI after successful purchase
    /// </summary>
    public void RefreshAfterPurchase(bool isLevelCompletion = false)
    {
        if (currentParam == null) return;
        
        // Update power text
        if (powerText != null)
        {
            powerText.text = string.Format(powerFormat, currentParam.PowerValue);
        }

        // Update power improvement text
        UpdatePowerImprovementText();
        
        // Update level text
        if (levelText != null)
        {
            levelText.text = string.Format(levelFormat, currentParam.Level);
        }
        
        // Update price text
        if (priceText != null)
        {
            int price = currentParam.GetUpgradePrice();
            priceText.text = string.Format(priceFormat, price);
        }
        
        // Update button interactability and image colors
        bool canAfford = currentParam.CanPurchaseUpgrade();
        if (purchaseButton != null)
        {
            purchaseButton.interactable = canAfford;
        }
        
        // Update image visuals based on affordability
        UpdateVisualState(canAfford);
        
        // Animate slider smoothly to new step value
        if (stepsProgressSlider != null)
        {
            AnimateSliderToValue(currentParam.CurrentLevelStep, isLevelCompletion);
        }
        
        // Play sound based on purchase type
        PlayPurchaseSound(isLevelCompletion);
        
        // Play level up animation and particles if level completion
        if (isLevelCompletion)
        {
            PlayLevelUpAnimation();
        }
    }
    
    /// <summary>
    /// Animate slider smoothly to target value
    /// </summary>
    private void AnimateSliderToValue(float targetValue, bool isLevelCompletion = false)
    {
        if (stepsProgressSlider == null) return;
        
        // Stop any existing animation
        if (sliderAnimationCoroutine != null)
        {
            StopCoroutine(sliderAnimationCoroutine);
        }
        
        sliderAnimationCoroutine = StartCoroutine(AnimateSliderCoroutine(targetValue, isLevelCompletion));
    }
    
    /// <summary>
    /// Coroutine to animate slider smoothly
    /// </summary>
    private IEnumerator AnimateSliderCoroutine(float targetValue, bool isLevelCompletion)
    {
        float startValue = stepsProgressSlider.value;
        float elapsedTime = 0f;
        
        if (isLevelCompletion)
        {
            // Disable button during level completion animation
            if (purchaseButton != null)
            {
                purchaseButton.interactable = false;
            }

            // Animate to max value first
            float maxValue = stepsProgressSlider.maxValue;
            while (elapsedTime < sliderAnimationDuration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / sliderAnimationDuration;
                float curveValue = sliderAnimationCurve.Evaluate(t);
                
                float currentValue = Mathf.Lerp(startValue, maxValue, curveValue);
                stepsProgressSlider.value = currentValue;
                
                yield return null;
            }
            
            // Snap to zero (the new target value)
            stepsProgressSlider.value = targetValue;
            
            // Re-enable button based on current affordability after animation completes
            UpdateAffordability();
        }
        else
        {
            while (elapsedTime < sliderAnimationDuration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / sliderAnimationDuration;
                float curveValue = sliderAnimationCurve.Evaluate(t);
                
                float currentValue = Mathf.Lerp(startValue, targetValue, curveValue);
                stepsProgressSlider.value = currentValue;
                
                yield return null;
            }
            
            // Ensure final value is set
            stepsProgressSlider.value = targetValue;
        }
        
        sliderAnimationCoroutine = null;
    }
    
    /// <summary>
    /// Play purchase sound based on purchase type
    /// </summary>
    private void PlayPurchaseSound(bool isLevelCompletion)
    {
        if (audioSource == null) return;
        
        AudioClip clipToPlay = isLevelCompletion ? levelPurchaseSound : stepPurchaseSound;
        
        if (clipToPlay != null)
        {
            audioSource.PlayOneShot(clipToPlay);
        }
    }
    
    /// <summary>
    /// Play level up animation with particles
    /// </summary>
    private void PlayLevelUpAnimation()
    {
        // Stop any existing level up animation
        if (levelUpAnimationCoroutine != null)
        {
            StopCoroutine(levelUpAnimationCoroutine);
        }
        
        levelUpAnimationCoroutine = StartCoroutine(LevelUpAnimationCoroutine());
    }
    
    /// <summary>
    /// Coroutine for level up animation sequence
    /// </summary>
    private IEnumerator LevelUpAnimationCoroutine()
    {
        // Play particle system if available
        if (levelUpParticles != null)
        {
            levelUpParticles.Play();
        }
        
        // Spawn shiny circle particles
        StartCoroutine(SpawnShinyCircleParticles());
        
        // Animate container scale
        if (containerRectTransform != null && containerCanvasGroup != null)
        {
            Vector3 originalScale = containerRectTransform.localScale;
            
            // Bring to front by setting sibling index
            containerRectTransform.SetAsLastSibling();
            
            // Scale up with bounce effect
            containerRectTransform.DOScale(originalScale * levelUpScaleAmount, levelUpScaleDuration * 0.5f)
                .SetEase(Ease.OutBack);
            
            yield return new WaitForSeconds(levelUpScaleDuration * 0.5f);
            
            // Scale back to normal
            containerRectTransform.DOScale(originalScale, levelUpScaleDuration * 0.5f)
                .SetEase(Ease.InBack);
        }
        
        levelUpAnimationCoroutine = null;
    }
    
    /// <summary>
    /// Spawn shiny circle particles around the container
    /// </summary>
    private IEnumerator SpawnShinyCircleParticles()
    {
        if (shinyCircleSprite == null) yield break;
        if (containerRectTransform == null) yield break;
        
        RectTransform parent = particleParent != null ? particleParent : containerRectTransform;
        if (parent == null) yield break;
        
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) yield break;
        
        // Get world space corners of the container rect
        Vector3[] corners = new Vector3[4];
        containerRectTransform.GetWorldCorners(corners);
        
        // Calculate rect bounds
        float left = corners[0].x;
        float right = corners[2].x;
        float bottom = corners[0].y;
        float top = corners[2].y;
        float width = right - left;
        float height = top - bottom;
        Vector2 centerPosition = containerRectTransform.position;
        
        for (int i = 0; i < shinyCircleCount; i++)
        {
            // Get random position along the rect edges
            Vector2 spawnPosition = GetRandomPositionOnRectEdge(left, right, bottom, top, width, height);
            
            // Create shiny circle GameObject
            GameObject circleObj = new GameObject("ShinyCircleParticle");
            RectTransform circleRect = circleObj.AddComponent<RectTransform>();
            Image circleImage = circleObj.AddComponent<Image>();

            // Ensure particle doesn't affect layout
            LayoutElement layoutElement = circleObj.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
            
            circleImage.sprite = shinyCircleSprite;
            circleImage.SetNativeSize();
            
            circleRect.SetParent(parent, false);
            circleRect.position = spawnPosition;
            circleRect.localScale = Vector3.zero;
            
            // Calculate direction outward from center
            Vector2 direction = (spawnPosition - centerPosition).normalized;
            float distance = Random.Range(80f, 250f);
            Vector2 targetPosition = spawnPosition + direction * distance;
            
            // Random size
            float randomSize = Random.Range(shinyCircleMinSize, shinyCircleMaxSize);
            Vector3 targetScale = Vector3.one * randomSize;
            
            // Animate shiny circle
            circleRect.DOScale(targetScale, 0.25f).SetEase(Ease.OutBack);
            circleRect.DOMove(targetPosition, shinyCircleAnimationDuration).SetEase(Ease.OutQuad);
            
            // Fade out
            CanvasGroup circleCanvasGroup = circleObj.AddComponent<CanvasGroup>();
            circleCanvasGroup.alpha = 1f;
            circleCanvasGroup.DOFade(0f, shinyCircleAnimationDuration).SetDelay(shinyCircleAnimationDuration * 0.4f);
            
            // Rotate
            circleRect.DORotate(new Vector3(0, 0, Random.Range(-180f, 180f)), shinyCircleAnimationDuration, RotateMode.FastBeyond360);
            
            // Destroy after animation
            circleRect.DOScale(Vector3.zero, 0.2f).SetDelay(shinyCircleAnimationDuration).OnComplete(() => {
                Destroy(circleObj);
            });
            
            yield return new WaitForSeconds(Random.Range(0.03f, 0.07f));
        }
    }
    
    /// <summary>
    /// Get random position on rect edge
    /// </summary>
    private Vector2 GetRandomPositionOnRectEdge(float left, float right, float bottom, float top, float width, float height)
    {
        // Randomly choose which edge (0=top, 1=right, 2=bottom, 3=left)
        int edge = Random.Range(0, 4);
        
        switch (edge)
        {
            case 0: // Top edge
                return new Vector2(Random.Range(left, right), top);
            case 1: // Right edge
                return new Vector2(right, Random.Range(bottom, top));
            case 2: // Bottom edge
                return new Vector2(Random.Range(left, right), bottom);
            case 3: // Left edge
                return new Vector2(left, Random.Range(bottom, top));
            default:
                return new Vector2((left + right) * 0.5f, (bottom + top) * 0.5f);
        }
    }
    
    private void OnEnable()
    {
        // Subscribe to upgrade purchased event
        PlayerProgressController.OnUpgradePurchased += OnUpgradePurchased;
    }
    
    private void OnDisable()
    {
        // Unsubscribe from event
        PlayerProgressController.OnUpgradePurchased -= OnUpgradePurchased;
    }
    
    /// <summary>
    /// Handle upgrade purchased event (from any parameter)
    /// </summary>
    private void OnUpgradePurchased(UpgradableParam param, bool isLevelCompletion)
    {
        // Refresh if this container's parameter was purchased
        if (param == currentParam)
        {
            RefreshAfterPurchase(isLevelCompletion);
        }
        else
        {
            // If another parameter was purchased, update affordability (balance changed)
            UpdateAffordability();
        }
    }
    
    /// <summary>
    /// Update button and image states based on current affordability
    /// Called when balance changes (e.g., after another upgrade purchase)
    /// </summary>
    public void UpdateAffordability()
    {
        if (currentParam == null) return;
        
        bool canAfford = currentParam.CanPurchaseUpgrade();
        
        // Update button interactability
        if (purchaseButton != null)
        {
            purchaseButton.interactable = canAfford;
        }
        
        // Update image visuals
        UpdateVisualState(canAfford);
    }
}
