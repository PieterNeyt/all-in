// Two that were made apart, and lightened apart, as one.
public partial class Sculpt
{
    public void Join(Sculpt other)
    {
        int first = points.Count;
        points.AddRange(other.points);
        normals.AddRange(other.normals);
        colors.AddRange(other.colors);
        surfaces.AddRange(other.surfaces);
        seconds.AddRange(other.seconds);
        foreach (int corner in other.triangles) triangles.Add(first + corner);
    }
}
