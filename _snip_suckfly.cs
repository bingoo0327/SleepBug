    class Flyer
    {
        public Transform T;
        public Vector2 Vel;
        public float RiseAccel;
        public bool Alive;
        public bool IsPrimary;
        public bool[] PegTouch;
        public int Cargo;       // 该球泡内水滴数（分裂球从 0 起）
        public Text CargoLabel;
    }

    struct Trash
    {
        public Transform T;
        public Vector2 Pos;
        public Vector2 Vel;
        public bool Alive;
        public float RespawnAt;
    }

    struct SuckFly
    {
        public Transform T;
        public Vector3 FromLocal;
        public Flyer Target;
        public float T0;
        public bool Arrived;
    }

    struct FlyDrop
    {
        public RectTransform Rt;
        public float T0;
        public Vector2 From;
        public Vector2 To;
        public bool Credited;
    }