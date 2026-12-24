/// <summary>
/// Hasar alabilen her şey bunu uygular (oyuncu gibi).
/// Mermi, lazer ve muhafızlar somut sınıfı değil bu arayüzü bilir.
/// </summary>
public interface IDamageable
{
    void TakeDamage(int amount);
}
