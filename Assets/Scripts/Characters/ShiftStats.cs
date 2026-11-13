// Penampung skor sederhana. HUD nanti tinggal membaca angka-angka ini.
public static class ShiftStats
{
    public static int Score;
    public static int Served;
    public static int Missed;
    public static float Rating = 5f;

    public static void Reset()
    {
        Score = 0;
        Served = 0;
        Missed = 0;
        Rating = 5f;
    }
}
