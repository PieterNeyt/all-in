// When the two pairs of the castle come, on its clock. An hour is 25 s: the first after half a minute, the second after eighty seconds, and none too late to do.
public static class NoteTimes
{
    public static float First = 19.3f, Second = 21.3f;
    const float Latest = 22.8f;

    public static bool IsTime(float clock, int given) => clock < Latest && (given == 0 && clock > First || given == 1 && clock > Second);
}
