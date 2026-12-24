#!/bin/bash
# Left before, right midnight: sheet.sh <folder>
cd "$1" && ffmpeg -loglevel error -y -i 1a.png -i 2a.png -i 1b.png -i 2b.png -i 1c.png -i 2c.png -i 1d.png -i 2d.png -i 1e.png -i 2e.png -filter_complex "xstack=inputs=10:grid=2x5,scale=1800:-1" sheet.png
