// Parked: everything after the puzzle of the dining hall.
export function later(after, edit) {
    edit('Scripts/HuntScreen.cs', `since < line.Length + 0.9f;`, `since < line.Shown;`);
    after('dinner', 'sleepy.1', 'sleepy', 'corridor', 'Bro|Stay awake, Pip. Talk to me. Talk about taxes.', 'Tourist|Taxes are so... cosy.');
    after('cellar', 'apart.1', 'apart', 'cellar', 'Host|Keep the pieces. Somebody always does.');
    edit('Resources/Parts/below.json', '"Not breakfast. Not yet."]', '"Not breakfast. Not yet.","The one with the arms asked about protein. I said yes.","The small one smiled all the way down.","Gravy is only patience."]');
}
