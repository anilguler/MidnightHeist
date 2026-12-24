/// <summary>
/// Elektrikle çalışan cihazlar (lazer, kamera). Sigorta kutusu SetPowered(false) ile kapatır.
/// </summary>
public interface IPowered
{
    void SetPowered(bool on);
}
