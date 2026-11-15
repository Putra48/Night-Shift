// Penampung skor sederhana. HUD dan layar hasil membaca angka-angka ini.
public static class ShiftStats
{
    public static int Score;
    public static int Served;
    public static int Missed;
    public static int PhenomenaChecked;   // fenomena yang berhasil diperiksa
    public static int PhenomenaTotal;     // fenomena yang muncul
    public static float Rating = 5f;

    public static void Reset()
    {
        Score = 0;
        Served = 0;
        Missed = 0;
        PhenomenaChecked = 0;
        PhenomenaTotal = 0;
        Rating = 5f;
    }
}