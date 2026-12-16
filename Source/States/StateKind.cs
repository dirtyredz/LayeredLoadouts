namespace LayeredLoadouts {

    // Manual states are toggled by the player (or panic, or Better Pawn Control); automatic states are owned by a
    // driver, such as the map's temperature, and are never set by hand.
    public enum StateKind : byte {
        Manual = 0,
        Automatic = 1
    }

}
