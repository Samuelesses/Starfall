using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine.Networking;

[System.Serializable]
public class SongData
{
    public string id;
    public string name;
    public string artist;
    public float bpm;
    public string audio;
    public string cover;
    public float offset;
}

[RequireComponent(typeof(Button))]
public class SongButton : MonoBehaviour
{
    [SerializeField] private string songId;

    private SongData songData;
    private AudioClip clip;
    private float lengthSeconds;
    private Button button;
    private TMP_Text titleText;
    private TMP_Text bpmText;
    private TMP_Text difficultyText;
    private RawImage coverRawImage;
    private RawImage borderRawImage;
    private Image coverImage;
    private bool isLoading;
    private bool hasLoadedSong;
    private bool hasPreparedData;
    private string songFolderPath;

    void Awake()
    {
        button = GetComponent<Button>();
        CacheTaggedUiReferences();
        button.interactable = true;
        button.onClick.RemoveListener(OnClick);
        button.onClick.AddListener(OnClick);

        PrepareVisualData();
    }

    private void PrepareVisualData()
    {
        if (hasPreparedData)
        {
            return;
        }

        if (!TryGetSongFolder(out songFolderPath))
        {
            return;
        }

        if (!TryLoadSongData(songFolderPath, out songData))
        {
            return;
        }

        ApplyMetadata();
        LoadCover(songFolderPath, songData.cover);
        hasPreparedData = true;
    }

    private IEnumerator LoadAudioAndSelect()
    {
        isLoading = true;
        button.interactable = false;

        if (!hasPreparedData)
        {
            PrepareVisualData();
        }

        if (!hasPreparedData)
        {
            isLoading = false;
            button.interactable = true;
            yield break;
        }

        if (!hasLoadedSong)
        {
            yield return LoadAudio(songFolderPath, songData.audio);
            lengthSeconds = clip != null ? Mathf.Max(0f, clip.length - 5f) : 0f;
            hasLoadedSong = clip != null;
        }

        isLoading = false;
        button.interactable = true;

        if (hasLoadedSong)
        {
            SongLoadManager.Instance.SelectSong(songData.name, songData.bpm, clip, lengthSeconds);
        }
    }

    private void CacheTaggedUiReferences()
    {
        Transform[] descendants = GetComponentsInChildren<Transform>(true);
        foreach (Transform child in descendants)
        {
            if (titleText == null && child.tag == "title")
            {
                titleText = child.GetComponent<TMP_Text>();
            }

            if (bpmText == null && child.tag == "bpm")
            {
                bpmText = child.GetComponent<TMP_Text>();
            }

            if (coverRawImage == null && child.tag == "cover")
            {
                coverRawImage = child.GetComponent<RawImage>();
            }

            if (difficultyText == null && child.tag == "difficulty")
            {
                difficultyText = child.GetComponent<TMP_Text>();
            }

            if (borderRawImage == null && child.tag == "border")
            {
                borderRawImage = child.GetComponent<RawImage>();
            }

            if (coverImage == null && child.tag == "cover")
            {
                coverImage = child.GetComponent<Image>();
            }
        }

        if (borderRawImage == null)
        {
            GameObject globalBorder = GameObject.FindGameObjectWithTag("border");
            if (globalBorder != null)
            {
                borderRawImage = globalBorder.GetComponent<RawImage>();
            }
        }

        if (borderRawImage == null)
        {
            Debug.LogWarning($"No RawImage with tag 'border' was found for '{name}'.", this);
        }
    }

    private bool TryGetSongFolder(out string songFolder)
    {
        songFolder = null;

        if (string.IsNullOrWhiteSpace(songId))
        {
            Debug.LogError($"{nameof(SongButton)} on '{name}' is missing songId.", this);
            return false;
        }

        songFolder = Path.Combine(Application.streamingAssetsPath, "songs", songId);
        if (!Directory.Exists(songFolder))
        {
            Debug.LogError($"Song folder not found: {songFolder}", this);
            return false;
        }

        return true;
    }

    private bool TryLoadSongData(string songFolder, out SongData data)
    {
        data = null;
        string dataPath = Path.Combine(songFolder, "data.json");

        if (!File.Exists(dataPath))
        {
            Debug.LogError($"Missing data.json: {dataPath}", this);
            return false;
        }

        data = JsonUtility.FromJson<SongData>(File.ReadAllText(dataPath));
        if (data == null)
        {
            Debug.LogError($"Invalid JSON in: {dataPath}", this);
            return false;
        }

        if (string.IsNullOrWhiteSpace(data.id))
        {
            data.id = songId;
        }

        return true;
    }

    private void ApplyMetadata()
    {
        if (songData == null)
        {
            return;
        }

        if (titleText != null)
        {
            titleText.text = songData.name;
        }

        if (bpmText != null)
        {
            float starsPerSecond = songData.bpm / 60f;
            bpmText.text = $"{Mathf.RoundToInt(songData.bpm)} BPM ({starsPerSecond:0.0} Stars / Second)";
        }

        string difficulty;
        Color difficultyColor;
        if (songData.bpm <= 100f)
        {
            difficulty = "EASY";
            difficultyColor = Color.green;
        }
        else if (songData.bpm <= 150f)
        {
            difficulty = "MEDIUM";
            difficultyColor = Color.yellow;
        }
        else
        {
            difficulty = "HARD";
            difficultyColor = Color.red;
        }

        if (difficultyText != null)
        {
            difficultyText.text = difficulty;
            difficultyText.color = difficultyColor;
        }

        if (borderRawImage != null)
        {
            borderRawImage.color = difficultyColor;
        }
    }

    private IEnumerator LoadAudio(string songFolder, string audioFile)
    {
        if (string.IsNullOrWhiteSpace(audioFile) || !audioFile.EndsWith(".mp3", System.StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError($"Invalid audio file '{audioFile}' for songId '{songId}'. Expected .mp3", this);
            yield break;
        }

        string path = Path.Combine(songFolder, audioFile);
        if (!File.Exists(path))
        {
            Debug.LogError($"Audio not found: {path}", this);
            yield break;
        }

        string url = "file:///" + path.Replace("\\", "/");
        using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.MPEG))
        {
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
            {
                clip = DownloadHandlerAudioClip.GetContent(request);
            }
        }

        if (clip == null)
        {
            Debug.LogError($"Failed to decode mp3: {path}", this);
        }
    }

    private void LoadCover(string songFolder, string coverFile)
    {
        if (string.IsNullOrWhiteSpace(coverFile))
        {
            return;
        }

        string path = Path.Combine(songFolder, coverFile);
        if (!File.Exists(path))
        {
            Debug.LogWarning($"Cover not found: {path}", this);
            return;
        }

        byte[] bytes = File.ReadAllBytes(path);
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(bytes))
        {
            Destroy(texture);
            Debug.LogWarning($"Failed to decode cover: {path}", this);
            return;
        }

        if (coverRawImage != null)
        {
            coverRawImage.texture = texture;
            coverRawImage.enabled = true;
            return;
        }

        if (coverImage == null)
        {
            Debug.LogWarning($"Cover RawImage/Image is not assigned on '{name}'.", this);
            return;
        }

        Sprite coverSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f)
        );

        coverImage.sprite = coverSprite;
        coverImage.preserveAspect = true;
        coverImage.enabled = true;
    }

    public void OnClick()
    {
        if (isLoading)
        {
            return;
        }

        if (hasLoadedSong && songData != null && clip != null)
        {
            SongLoadManager.Instance.SelectSong(songData.name, songData.bpm, clip, lengthSeconds);
            return;
        }

        StartCoroutine(LoadAudioAndSelect());
    }

    private void OnDisable()
    {
        isLoading = false;
        if (button != null)
        {
            button.interactable = true;
        }
    }
}
