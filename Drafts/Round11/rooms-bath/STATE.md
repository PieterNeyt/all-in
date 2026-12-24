# rooms-bath: state
Done: places, hiding places, noise, look, first round of saving triangles.

- `Assets/Editor/Models/BathPlaces.cs`: where loot and people go, and the new furniture. `Check/edit.js` makes the edited BathHouse.cs and RoomScenery.cs from `Base`.
- `bash Check/run.sh BathHouse count check "name:x,y,z:x,y,z:fov:bright"`: makes FIXES.md, counts, tests all places, draws to `Pictures/`. Last: 0 wrong, 319k triangles.
- `bash Check/walk.sh` (after run.sh): the hunter's ground. Last: all doors, all hiding places and the bath reached.
- `check.sh castle net night loot rooms-a demon gerald StandIn rooms-bath`: 0 errors.

If triangles must go down further: vault 35k, tiles 32k, bath 25k in the shell; washbasins 8k each.
