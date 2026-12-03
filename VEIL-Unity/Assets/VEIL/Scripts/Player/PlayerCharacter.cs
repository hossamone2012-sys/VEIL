namespace VEIL.Player
{
    /// <summary>Lightweight identity record used by events and save data.</summary>
    public readonly struct PlayerCharacter
    {
        public readonly CharacterKind Kind;
        public PlayerCharacter(CharacterKind kind) => Kind = kind;
        public bool IsLightBearer => Kind == CharacterKind.HOSS;
        public bool IsEchoBearer => Kind == CharacterKind.ABDO;
    }
}
