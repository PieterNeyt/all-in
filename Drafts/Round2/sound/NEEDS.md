# Needs from others

Plan.cs (6 film), so that the mouths in the film follow the new manner of talking (Manner.cs):
- old: `static readonly List<Syllable>[] spoken = Array.ConvertAll(Lines, Syllables);`
- new: `static readonly List<Syllable>[] spoken = Array.ConvertAll(Lines, Manner.Syllables);`

StoryLinks.cs / Stage.cs / HostActor.cs (1 pace), at the moment he lets go of the chain and runs, on both computers:
- `Mixer.Here.Sting("He runs");` 7.4 s, blow at 0 s, cut off at the end. Everything else sinks by itself.
- `Mixer.Here.Play("Door flies open", door.transform.position + Vector3.up * 1.5f);` the leaf hits the wall after 0.13 s.

DinnerSetup.cs and other setups with a list of sounds only need the two names when they are used there. The Hall takes everything in Assets/Sounds.
