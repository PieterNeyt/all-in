# All flat pieces in four sheets: above as it was, below as it becomes; 0.5, 2 and 6 m.
cd "$1"; j() { o=$1; shift; a=(); for i in "$@"; do a+=(-i "$i.png"); done; ffmpeg -y -loglevel error "${a[@]}" -filter_complex "vstack=inputs=$#" "$o.jpg"; }
j sheet1 masonry "stone blocks" "stone floor"; j sheet2 plaster wallpaper "striped paper"; j sheet3 "door wood" carpet velvet leather; j sheet4 iron brass "bath tiles" skin plain
