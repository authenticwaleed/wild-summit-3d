using UnityEngine;

namespace WildSummit.Core.Definitions
{
    /// <summary>
    /// Game audio set (D-52). All clips are original, synthesised by tools/audio/synth_audio.py (no third-party audio).
    /// Built by WildSummit.EditorTools.Audio.AudioSetup and referenced from <see cref="GameDatabase.audio"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Wild Summit/Audio Set", fileName = "AudioSet")]
    public sealed class AudioSet : ScriptableObject
    {
        [Header("Music + ambience (looping)")]
        public AudioClip music;
        public AudioClip ambientOcean;
        public AudioClip ambientJungle;

        [Header("Player")]
        public AudioClip jump;
        public AudioClip land;
        public AudioClip[] grab = new AudioClip[0];
        public AudioClip[] stepSand = new AudioClip[0];
        public AudioClip[] stepGrass = new AudioClip[0];
        public AudioClip[] stepRock = new AudioClip[0];
        public AudioClip[] stepWood = new AudioClip[0];   // D-77: bridges, planks, decks

        [Header("Feedback")]
        public AudioClip pickup;
        public AudioClip checkpoint;
        public AudioClip complete;
        [Header("Trap warnings (D-64)")]
        public AudioClip trapCreak;
        public AudioClip trapRumble;
        public AudioClip trapRockfall;   // rocks crashing onto the path (D-60)
        public AudioClip[] stars;        // results star chimes, one per star, rising (D-67)
        public AudioClip uiClick;
    }
}
