# First play
## 1. A door that is no longer locked does not go on saying so
Whoever pulled at it in the last 2.5 s read "Locked." although the key was found by then, and one click opens it.

## Assets/Scripts/Door.cs

OLD
```
    public string Prompt => Time.time - tried < 2.5f ?
```
NEW
```
    public string Prompt => Now.IsLocked && Time.time - tried < 2.5f ?
```
