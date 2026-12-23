# Dinner: what to run, in this order

The blocks were checked against the Assets of now (keys, talk, sit, chain and diningdoor are in).

```
cp -r Drafts/Round8/dinner/Assets/. Assets/
cp Drafts/Round8/dinner/AgentScripts/TryDinner.cs AgentScripts/TryDinner.cs
node AgentScripts/fixes.js Drafts/Round8/dinner/FIXES.md
node AgentScripts/fixes.js Drafts/Round8/dinner/FIXES.md really
bash AgentScripts/go.sh
unity command --project-path . script eval --timeout 590 'VoiceSound.Make(); return "ok voices";' </dev/null
unity command --project-path . script eval --timeout 590 'return VillainSound.Make();' </dev/null
unity command --project-path . script eval --timeout 590 'return MixerSetup.Refresh();' </dev/null
unity command --project-path . script eval --timeout 590 'DinnerSetup.Build(); return "ok dinner";' </dev/null
bash AgentScripts/trial.sh Dinner TryDinner TryDinner.Run "" 300
```

Three new voice lines: dinner.game.1, dinner.game2.1, dinner.game3.1, and seven lines with new words (wrong2-4, closer1-2). dinner.shoes and dinner.shoesanswer are gone. In `AgentScripts/everything.sh`, `VillainSound.Make()` belongs with the other sounds, before MixerSetup.Refresh.

Look at in the pictures and tune (F-menu, Dinner/...): how he rises from the chair, the laughing pose, Light on the table 45, Light of a card that lies right 1.6, Slam shakes 3.2.

No dependency on the sit work: he is only posed here while he rises and laughs. Order 33 comes after DinnerPoses (32).
