namespace RoomSiege.UI
{
    // A nearby object may consume a pinch without moving it (for example during combat).
    public interface IWorldNearAction
    {
        bool TryNearAction();
    }
}
