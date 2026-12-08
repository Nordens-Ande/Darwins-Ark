using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Audio;

using System.Collections.Generic;
using System.Collections;
using Assets.Scripts.Environment;

public class SoundManager : SingletonManager<SoundManager>
{

    //public static SoundManager Instance = null;
    [SerializeField] private AudioClip backgroundMusic = null;
    [SerializeField] private AudioSource backgroundMusicPlayer; //Where the backgroundmusic will be played 
    [SerializeField] private List<AudioClip> backgroundMusicList = new List<AudioClip>();
    [SerializeField] private List<AudioClip> fireBackgroundList = new List<AudioClip>();
    [SerializeField] private List<AudioClip> iceBackgroundList = new List<AudioClip>();
    [SerializeField]private List<AudioClip> tempBackgroundList = new List<AudioClip>();
    [SerializeField] private int silenceOffsetMin = 5;
    [SerializeField] private int silenceOffsetMax = 20;
    private bool backgroundMusicIsPlaying = false;
    private bool isShuffling = false;
    private float currentSongLeangth = 0;
    private float songLeangthMax;

    [SerializeField] private bool PlayNextSong = false;

    //List that holds all the audio in form of scriptable objects created 
    [SerializeField] private List<SO_SoundEffect> soundEffectsList;

    //Dictonary to get soundclips with audiotype
    private Dictionary<AudioType, AudioClip> soundIndex = new Dictionary<AudioType, AudioClip>();

    //Dictonary for mixertype, used in Playsoundeffectscript
    [SerializeField] private Dictionary<MixerType, AudioMixerGroup> mixerIndex = new Dictionary<MixerType, AudioMixerGroup>();

    private BiomeManager biomeManager;

    private void Start()
    {
        biomeManager = BiomeManager.Instance;

        if(iceBackgroundList.Count > 0 && fireBackgroundList.Count > 0) 
        {
            biomeManager.OnBiomeChange += OnBiomeChangeSound;
        }

        tempBackgroundList.AddRange(backgroundMusicList);
        foreach (SO_SoundEffect audio in soundEffectsList)
        {
            if (audio.Clip == null) continue;
            soundIndex.Add(audio.AudioType, audio.Clip);
        }

        InstantiateShuffle();
    }


    void InstantiateShuffle() 
    {
        isShuffling = true;
        songLeangthMax = backgroundMusic.length;
        StartCoroutine(ShuffleSongs());
        ShuffleBackgroundMusic();
        //StartBackgroundMusic(1f);
    }

    void ShuffleBackgroundMusic() 
    {
        if (isShuffling) 
        {
            return;
        }

        else if (backgroundMusicIsPlaying) 
        {
            currentSongLeangth += Time.deltaTime;
            if(currentSongLeangth > songLeangthMax) 
            {
                isShuffling = true;
                backgroundMusicIsPlaying = false;
                currentSongLeangth = 0;
                //StopBackgroundMusic();
                StartCoroutine(ShuffleSongs());

            }
        
        }
    }

    public void OnBiomeChangeSound(BiomeType type) 
    {
        if (type == BiomeType.fire)
        {
            isShuffling = true;
            tempBackgroundList.Clear();
            tempBackgroundList.AddRange(fireBackgroundList);
            StartCoroutine(ShuffleSongs());
        }
        else if (type == BiomeType.Ice) 
        {
            isShuffling = true;
            tempBackgroundList.Clear();
            tempBackgroundList.AddRange(iceBackgroundList);
            StartCoroutine(ShuffleSongs());
        }
        else 
        {
            return;
        }
    }

    IEnumerator ShuffleSongs() 
    {
        tempBackgroundList.Remove(backgroundMusic);
        StopBackgroundMusic();

        yield return new WaitForSeconds(Random.Range(silenceOffsetMin, silenceOffsetMax));

        if(tempBackgroundList.Count == 0) 
        {
            tempBackgroundList.AddRange(backgroundMusicList);
            AudioClip clip = tempBackgroundList[Random.Range(0, tempBackgroundList.Count)];
            backgroundMusic = clip;
            songLeangthMax = clip.length;
            StartBackgroundMusic(1f);
            backgroundMusicIsPlaying = true;
            isShuffling = false;
        }
        else 
        {
            AudioClip clip = tempBackgroundList[Random.Range(0, tempBackgroundList.Count)];
            backgroundMusic = clip;
            songLeangthMax = clip.length;
            StartBackgroundMusic(1f);
            backgroundMusicIsPlaying = true;
            isShuffling = false;
        }

    }

    //Starts the backgroundmusic
    public void StartBackgroundMusic(float volume) 
    { 
        backgroundMusicPlayer.clip = backgroundMusic;
        backgroundMusicPlayer.volume = volume;
        backgroundMusicPlayer.Play();
    }

    //Stops the backgroundmusic
    public void StopBackgroundMusic() 
    {
        backgroundMusicPlayer.Stop();
    }

    //Changes the backgroudmusic
    public void SetBackgroundMusic(AudioClip clip) 
    {
        backgroundMusic = clip;
        backgroundMusicPlayer.clip = backgroundMusic;
    }

    //Useless??? But it does store all the sound logic in this manager
    public void PlaySoundeffect(AudioSource source, AudioClip clip) 
    { 
        source.PlayOneShot(clip);
    }

    //Will return the audioclip that has the audiotype as the key
    //Makes it more secure then relying on strings
    public AudioClip GetAudioClipFromIndex(AudioType type) 
    {
        if (soundIndex.ContainsKey(type))
        {
            return soundIndex[type];
        }
        else 
        {
            Debug.Log(type + " has no soundclip attached");
            return null; 
        }
    }

    //Gets the soundeffect of type and then plays from set audiosource
    public void PlaySoundeffectFromIndex(AudioSource source, AudioType type, float volume) 
    { 
        AudioClip clip = GetAudioClipFromIndex(type);
        source.PlayOneShot(clip,volume);
    }

    //Made customized playclipatpoint but so the audiomixer and mindistance and maxdistance are included
    public void PlaySoundEffectAtVec3(Vector3 position, AudioClip clip, float minDistance, float maxDistance, float volume /*MixerType mixerType*/) 
    {
        GameObject audioObj = new GameObject("Temp audio");
        audioObj.transform.position = position;
        AudioSource audioSource = audioObj.transform.AddComponent<AudioSource>();
        //audioSource.outputAudioMixerGroup = mixerIndex[mixerType]; //Can be unstable, no check if it exists
        audioSource.clip = clip;
        audioSource.minDistance = minDistance;
        audioSource.maxDistance = maxDistance;
        audioSource.volume = volume;
        audioSource.loop = false;
        audioSource.playOnAwake = true;
        InstantiateSoundEffect(audioObj, clip, volume);
    }

    //Creates and destroyes the temporery gameobject after the clip finished playing
    //OBS used in PlaySOundEffectAtVec3
    private void InstantiateSoundEffect(GameObject source, AudioClip clip, float volume) 
    { 
        //GameObject obj = Instantiate(source);
        AudioSource audio = source.GetComponent<AudioSource>();
        audio.PlayOneShot(clip);
        //Destroy(source.gameObject);
        StartCoroutine(DestroySoundAfter(source, audio));
    }

    IEnumerator DestroySoundAfter(GameObject obj, AudioSource source) 
    {
        while(source.isPlaying) 
        {
            yield return null;
        }
        Destroy(obj);
    }

    //When eventsystem is implemented this method can subscribe to it 
    public void BossBackgroundMusic() 
    {
        backgroundMusicPlayer.Stop();
        backgroundMusic = soundIndex[AudioType.backgroundMusic_bossfight];
        backgroundMusicPlayer.clip = backgroundMusic;
        backgroundMusicPlayer.Play();
    }

    //Sets the backgroundmusic back to Idle
    public void IdleBackgroundMusic() 
    {
        backgroundMusicPlayer.Stop();
        backgroundMusic = soundIndex[AudioType.backgroundMusic_Idle];
        backgroundMusicPlayer.clip = backgroundMusic;
        backgroundMusicPlayer.Play();
    }

    public void SetBackgroundMusicVolume(float volume) 
    { 
        backgroundMusicPlayer.volume = volume;
    }

    private void Update()
    {
        ShuffleBackgroundMusic();

        if (PlayNextSong) 
        {
            InstantiateShuffle();
            PlayNextSong = false;
        }
    }
}
