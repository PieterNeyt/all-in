# Sources for voice and place of sound (looked up 23/12/2026)

- Voice packets go unreliable, with a number for the order; the host relays: [Dissonance protocol](https://dissonance.readthedocs.io/en/latest/Reference/Networking/Network-Protocol.html). Free library that also runs on Netcode, not used: [UniVoice](https://github.com/adrenak/univoice).
- 4 bit IMA ADPCM with its state in front of every 20 ms packet, no packets in silence: [RFC 3551, 4.1 and 4.5.1](https://www.rfc-editor.org/rfc/rfc3551.txt).
- Jitter buffer that plays a little faster or slower, and hides a lost piece: [Liang, Färber, Girod 2003](https://web.stanford.edu/~bgirod/pdfs/LiangMM2003.pdf) (only the search summary read). Two clocks always drift: [US 9942119](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/9942119) (summary).
- Open microphone: threshold above the noise that is followed, stays open 40 to 300 ms: [US 7653536](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/7653536) (summary). Ours holds 400 ms.
- Microphone in a clip that goes round, GetPosition, null when it fails: [Unity Microphone](https://docs.unity3d.com/ScriptReference/Microphone.GetPosition.html), [Start](https://docs.unity3d.com/cn/6000.0/ScriptReference/Microphone.Start.html).
- Unity pans and fades before OnAudioFilterRead, so play a clip of ones and multiply: [forum](https://discussions.unity.com/t/onaudiofilterread-sound-spatialisation/602467) (users, not Unity). Order of filters, audio thread: [OnAudioFilterRead](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/monobehaviour/onaudiofilterread.md).
- Spread 0 makes a stereo sound mono at one place: [AudioSource.spread](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/audiosource/spread).
- Time between the ears (a/c)(angle + sin angle), head of 87.5 mm: [Aaronson and Hartmann on Woodworth](https://web.pa.msu.edu/acoustics/woodworth.pdf).
- Shadow of the head as one pole and one zero, zero 1.05 + 0.95 cos(1.2 angle): [Brown and Duda 1998](https://escholarship.org/content/qt0cr9d23p/qt0cr9d23p_noSplash_c6f0ae8be6c4003ba4f479c6ef3d369b.pdf).
- Height is mostly the shape of your own ear; a band near 8 kHz sounds "above" (Blauert): [review](https://pmc.ncbi.nlm.nih.gov/articles/PMC6367479). So ours is only a hint of 5 dB.
- Rooms and portals, the sound bends round the doorway: [Wwise](https://www.audiokinetic.com/en/blog/rooms-and-portals-with-wwise-spatial-audio) (summary).
- One echo for all sounds: Unity has a global reverb behind reverb zones ([reverbZoneMix](https://docs.unity3d.com/ScriptReference/AudioSource-reverbZoneMix.html)), but nothing says whether it hears what our own filters make. So we have our own: eight delay lines that feed each other.
