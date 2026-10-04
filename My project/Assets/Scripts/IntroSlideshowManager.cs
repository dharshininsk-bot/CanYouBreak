using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class IntroSlideshowManager : MonoBehaviour
{
    public enum SlideType
    {
        Image,
        Video
    }

    [System.Serializable]
    public class IntroSlide
    {
        [Header("Slide Content")]
        public string slideTitle;
        public SlideType type = SlideType.Image;
        
        [Tooltip("Image sprite to display (if SlideType is Image).")]
        public Sprite slideImage;
        
        [Tooltip("Video clip to play (if SlideType is Video).")]
        public VideoClip slideVideoClip;

        [Header("Audio Settings")]
        [Tooltip("Audio clip to play during this slide (Optional).")]
        public AudioClip slideMusic;
        
        [Tooltip("Should the slide music loop?")]
        public bool loopMusic = false;
        
        [Range(0f, 1f)]
        public float musicVolume = 1f;

        [Header("Duration Settings")]
        [Tooltip("Auto-advance duration in seconds. Set to 0 for manual click only.")]
        public float autoAdvanceDuration = 0f;
    }

    [Header("1. UI Elements")]
    [Tooltip("The main Intro Canvas container.")]
    public GameObject introCanvas;

    [Tooltip("Play Button GameObject on the initial start screen.")]
    public Button playButton;

    [Tooltip("Container GameObject holding the slideshow UI (hidden until Play is clicked).")]
    public GameObject slideshowContainer;

    [Tooltip("UI Image component to display image slides.")]
    public Image slideDisplayImage;

    [Tooltip("UI RawImage component to display video slides.")]
    public RawImage slideDisplayRawImage;

    [Tooltip("VideoPlayer component for video slides. If unassigned, will auto-create.")]
    public VideoPlayer videoPlayer;

    [Header("Navigation Buttons & Customization")]
    public Button nextButton;
    public Button previousButton;
    public Button skipButton;

    [Header("2. Slideshow Configuration")]
    public List<IntroSlide> slides = new List<IntroSlide>();

    [Header("3. Audio Source")]
    [Tooltip("AudioSource to play slide music. If unassigned, will auto-create.")]
    public AudioSource slideAudioSource;

    [Header("4. Scene Transition Settings")]
    [Tooltip("Optional: Name of the scene to load after completing the intro slideshow. Leave blank to stay in current scene.")]
    public string sceneToLoadName = "";

    [Header("5. Completion Event")]
    [Tooltip("Event triggered when the intro slideshow finishes or is skipped (e.g. start gameplay, enable player).")]
    public UnityEvent onIntroFinished;

    // Private state
    private int currentSlideIndex = 0;
    private RenderTexture videoRenderTexture;
    private Coroutine autoAdvanceCoroutine;

    void Start()
    {
        // Setup AudioSource
        if (slideAudioSource == null)
        {
            slideAudioSource = gameObject.GetComponent<AudioSource>();
            if (slideAudioSource == null)
            {
                slideAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        slideAudioSource.playOnAwake = false;

        // Setup VideoPlayer
        if (videoPlayer == null)
        {
            videoPlayer = gameObject.GetComponent<VideoPlayer>();
            if (videoPlayer == null)
            {
                videoPlayer = gameObject.AddComponent<VideoPlayer>();
            }
        }
        videoPlayer.playOnAwake = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;

        // Auto-build dynamic UI if not assigned in inspector
        EnsureDynamicUI();

        // Unlock cursor for UI
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Hide navigation buttons if present
        if (playButton != null) playButton.gameObject.SetActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(false);
        if (previousButton != null) previousButton.gameObject.SetActive(false);
        if (skipButton != null) skipButton.gameObject.SetActive(false);

        if (introCanvas != null) introCanvas.SetActive(true);

        // Directly launch slideshow
        StartSlideshow();
    }

    void Update()
    {
        // Change slide on left mouse click anywhere on screen (or Space / Enter key)
        if (slideshowContainer != null && slideshowContainer.activeSelf)
        {
            bool wasClicked = false;

            // Unity Input System package check
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;

            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                wasClicked = true;
            }

            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
            {
                wasClicked = true;
            }

            if (wasClicked)
            {
                NextSlide();
            }
        }
    }

    private void EnsureDynamicUI()
    {
        if (introCanvas == null)
        {
            Canvas canvasComp = FindFirstObjectByType<Canvas>();
            if (canvasComp != null)
            {
                introCanvas = canvasComp.gameObject;
            }
            else
            {
                introCanvas = new GameObject("IntroCanvas");
                Canvas c = introCanvas.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 999;
                CanvasScaler scaler = introCanvas.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                introCanvas.AddComponent<GraphicRaycaster>();
            }
        }

        // 1. Slideshow Container (Fullscreen)
        if (slideshowContainer == null)
        {
            Transform existing = introCanvas.transform.Find("SlideshowContainer");
            if (existing != null)
            {
                slideshowContainer = existing.gameObject;
            }
            else
            {
                slideshowContainer = new GameObject("SlideshowContainer", typeof(RectTransform));
                slideshowContainer.transform.SetParent(introCanvas.transform, false);
                RectTransform rt = slideshowContainer.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
            }
        }

        // 2. Fullscreen Image Display
        if (slideDisplayImage == null)
        {
            Transform existingImg = slideshowContainer.transform.Find("SlideDisplayImage");
            if (existingImg != null)
            {
                slideDisplayImage = existingImg.GetComponent<Image>();
            }
            else
            {
                GameObject imgGO = new GameObject("SlideDisplayImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                imgGO.transform.SetParent(slideshowContainer.transform, false);
                RectTransform rt = imgGO.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                slideDisplayImage = imgGO.GetComponent<Image>();
                slideDisplayImage.preserveAspect = false; // Stretch full screen
            }
        }

        // 3. Fullscreen RawImage Display (for Videos)
        if (slideDisplayRawImage == null)
        {
            Transform existingRaw = slideshowContainer.transform.Find("SlideDisplayRawImage");
            if (existingRaw != null)
            {
                slideDisplayRawImage = existingRaw.GetComponent<RawImage>();
            }
            else
            {
                GameObject rawGO = new GameObject("SlideDisplayRawImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
                rawGO.transform.SetParent(slideshowContainer.transform, false);
                RectTransform rt = rawGO.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                slideDisplayRawImage = rawGO.GetComponent<RawImage>();
            }
        }
    }

    /// <summary>
    /// Triggered to start the slideshow
    /// </summary>
    public void StartSlideshow()
    {
        Debug.Log("[IntroSlideshow] Starting Intro Slideshow.");

        if (playButton != null) playButton.gameObject.SetActive(false);
        if (slideshowContainer != null) slideshowContainer.SetActive(true);

        currentSlideIndex = 0;
        ShowSlide(currentSlideIndex);
    }

    private void ShowSlide(int index)
    {
        if (slides == null || slides.Count == 0)
        {
            Debug.LogWarning("[IntroSlideshow] No slides configured!");
            FinishIntro();
            return;
        }

        if (index < 0 || index >= slides.Count)
        {
            FinishIntro();
            return;
        }

        currentSlideIndex = index;
        IntroSlide slide = slides[currentSlideIndex];

        // Stop previous auto advance timer
        if (autoAdvanceCoroutine != null)
        {
            StopCoroutine(autoAdvanceCoroutine);
            autoAdvanceCoroutine = null;
        }

        // Force full screen stretch on container & image components
        if (slideshowContainer != null)
        {
            RectTransform rt = slideshowContainer.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }

        // Handle Image vs Video Display
        if (slide.type == SlideType.Image)
        {
            if (videoPlayer != null && videoPlayer.isPlaying)
            {
                videoPlayer.Stop();
            }

            if (slideDisplayRawImage != null) slideDisplayRawImage.gameObject.SetActive(false);
            if (slideDisplayImage != null)
            {
                slideDisplayImage.gameObject.SetActive(true);
                slideDisplayImage.sprite = slide.slideImage;
                slideDisplayImage.color = Color.white; // Ensure opaque white tint so sprite renders fully

                RectTransform rt = slideDisplayImage.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
            }
        }
        else if (slide.type == SlideType.Video)
        {
            if (slideDisplayImage != null) slideDisplayImage.gameObject.SetActive(false);
            if (slideDisplayRawImage != null)
            {
                slideDisplayRawImage.gameObject.SetActive(true);
                slideDisplayRawImage.color = Color.white; // Ensure non-transparent white tint

                RectTransform rt = slideDisplayRawImage.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }

                if (slide.slideVideoClip != null)
                {
                    if (videoPlayer == null)
                    {
                        videoPlayer = gameObject.GetComponent<VideoPlayer>();
                        if (videoPlayer == null) videoPlayer = gameObject.AddComponent<VideoPlayer>();
                    }

                    // Setup VideoPlayer Audio
                    if (slideAudioSource != null)
                    {
                        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
                        videoPlayer.EnableAudioTrack(0, true);
                        videoPlayer.SetTargetAudioSource(0, slideAudioSource);
                    }
                    else
                    {
                        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
                    }

                    // Setup Render Texture for Video
                    if (videoRenderTexture == null || !videoRenderTexture.IsCreated())
                    {
                        int width = Screen.width > 0 ? Screen.width : 1920;
                        int height = Screen.height > 0 ? Screen.height : 1080;
                        videoRenderTexture = new RenderTexture(width, height, 24);
                        videoRenderTexture.Create();
                    }

                    videoPlayer.renderMode = VideoRenderMode.RenderTexture;
                    videoPlayer.targetTexture = videoRenderTexture;
                    slideDisplayRawImage.texture = videoRenderTexture;

                    videoPlayer.clip = slide.slideVideoClip;
                    videoPlayer.isLooping = slide.loopMusic;
                    videoPlayer.Play();
                }
                else
                {
                    Debug.LogWarning($"[IntroSlideshow] Slide {index + 1} is set to Video but Video Clip is missing in Inspector!");
                }
            }
        }

        // Handle Music for Slide
        if (slideAudioSource != null)
        {
            slideAudioSource.Stop();
            if (slide.slideMusic != null)
            {
                slideAudioSource.clip = slide.slideMusic;
                slideAudioSource.loop = slide.loopMusic;
                slideAudioSource.volume = slide.musicVolume;
                slideAudioSource.Play();
            }
        }

        // Auto Advance Timer if set
        if (slide.autoAdvanceDuration > 0f)
        {
            autoAdvanceCoroutine = StartCoroutine(AutoAdvanceRoutine(slide.autoAdvanceDuration));
        }

        Debug.Log($"[IntroSlideshow] Displaying Slide {currentSlideIndex + 1}/{slides.Count}: {slide.slideTitle}");
    }

    private IEnumerator AutoAdvanceRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);
        NextSlide();
    }

    public void NextSlide()
    {
        if (currentSlideIndex < slides.Count - 1)
        {
            ShowSlide(currentSlideIndex + 1);
        }
        else
        {
            FinishIntro();
        }
    }

    public void PreviousSlide()
    {
        if (currentSlideIndex > 0)
        {
            ShowSlide(currentSlideIndex - 1);
        }
    }

    public void FinishIntro()
    {
        Debug.Log("[IntroSlideshow] Intro Slideshow finished -> Hiding UI and starting game.");

        if (autoAdvanceCoroutine != null)
        {
            StopCoroutine(autoAdvanceCoroutine);
            autoAdvanceCoroutine = null;
        }

        if (slideAudioSource != null && slideAudioSource.isPlaying)
        {
            slideAudioSource.Stop();
        }

        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            videoPlayer.Stop();
        }

        if (introCanvas != null)
        {
            introCanvas.SetActive(false);
        }

        // Invoke event to start gameplay
        onIntroFinished?.Invoke();

        // Load scene if scene name is provided
        if (!string.IsNullOrEmpty(sceneToLoadName))
        {
            Debug.Log($"[IntroSlideshow] Loading scene: '{sceneToLoadName}'");
            SceneManager.LoadScene(sceneToLoadName);
        }
    }

    void OnDestroy()
    {
        if (videoRenderTexture != null)
        {
            videoRenderTexture.Release();
            Destroy(videoRenderTexture);
        }
    }
}
