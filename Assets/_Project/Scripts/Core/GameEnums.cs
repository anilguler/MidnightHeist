/// <summary>Oyunun üst düzey durumları. GameStateManager bunları yönetir.</summary>
public enum GameState
{
    MainMenu,
    Playing,
    Paused,
    GameOver,
    LevelComplete
}

/// <summary>Oyuncunun hareket modu. Her modun hızı ve gürültü yarıçapı farklıdır.</summary>
public enum MoveMode
{
    Sneak,
    Walk,
    Run
}

/// <summary>Oyuncunun elindeki silah.</summary>
public enum WeaponType
{
    Knife,
    Pistol
}
