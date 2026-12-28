#!/bin/bash
# rooms.sh: plays Night, looks around in the witch room, one sheet Temp/Shots/rooms.png
cd "$(dirname "$0")/.."; bash AgentScripts/trial.sh Night SeeIngredients SeeIngredients.InGame "[]" 100
cd Temp/Shots; ffmpeg -y -loglevel error -i room_pantry.png -i room_potions.png -i room_shelf.png -i room_plants.png -i room_kettle.png -i room_book.png -filter_complex "[0][1]hstack[a];[2][3]hstack[b];[4][5]hstack[c];[a][b][c]vstack=3,scale=1900:-1" rooms.png
