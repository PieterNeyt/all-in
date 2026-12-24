# Small rooms: changes to existing files

After castle. Dry run from the project root: `node AgentScripts/fixes.js Drafts/Round10/small/FIXES.md`

## Assets/Editor/CastleSetup.cs

OLD
```
        var moving = new GameObject("Castle").AddComponent<Moving>();
```
NEW
```
        // Before the vents and the carpets look for a free place.
        report.Add(SmallRoomsSetup.Add(rooms, partner.View.transform));

        var moving = new GameObject("Castle").AddComponent<Moving>();
```
