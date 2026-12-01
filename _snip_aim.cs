    void HandleAimInput()
    {
        if (_ballsLeft <= 0) return;
        if (_settleRoot != null && _settleRoot.activeSelf) return;

        // 键盘微调（相对竖直的偏角 ↔ 相对 +X 的 5~175）
        float aimFromX = AimDegToFromX(_aimDeg);
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            aimFromX = Mathf.Clamp(aimFromX + 120f * Time.deltaTime, AimMinDegFromX, AimMaxDegFromX);
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            aimFromX = Mathf.Clamp(aimFromX - 120f * Time.deltaTime, AimMinDegFromX, AimMaxDegFromX);
        _aimDeg = AimFromXToDeg(aimFromX);
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Launch();
            return;
        }

        // 微信小游戏：触摸常映射成鼠标，但拖动时 mousePosition 可能不更新；优先用 Touch
        bool down = Input.GetMouseButtonDown(0);
        bool held = Input.GetMouseButton(0);
        bool up = Input.GetMouseButtonUp(0);
        if (Input.touchCount > 0)
        {
            var phase = Input.GetTouch(0).phase;
            if (phase == TouchPhase.Began) down = true;
            if (phase == TouchPhase.Moved || phase == TouchPhase.Stationary) held = true;
            if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled) up = true;
        }

        Vector3 screen = PointerScreen();

        if (down)
        {
            if (IsOverBlockingUi(screen))
                return;
            _aiming = true;
            _aimLostFrames = 0;
            AimFromScreen(screen);
        }
        else if (_aiming && held)
        {
            _aimLostFrames = 0;
            AimFromScreen(screen);
        }
        else if (_aiming && up)
        {
            _aiming = false;
            _aimLostFrames = 0;
            if (!IsOverBlockingUi(screen))
                Launch();
        }
        else if (_aiming && !held && !up)
        {
            // 微信偶发丢一帧指针，连续丢才取消瞄准
            _aimLostFrames++;
            if (_aimLostFrames >= 3)
            {
                _aiming = false;
                _aimLostFrames = 0;
            }
        }
    }

    static Vector3 PointerScreen()
    {
        if (Input.touchCount > 0) return Input.GetTouch(0).position;
        return Input.mousePosition;
    }

    bool IsOverBlockingUi()
    {
        return IsOverBlockingUi(PointerScreen());
    }

    bool IsOverBlockingUi(Vector3 screenPos)
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null) return false;
        var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = screenPos };
        var results = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(ped, results);
        for (int i = 0; i < results.Count; i++)
        {
            var go = results[i].gameObject;
            if (go == null) continue;
            if (go.GetComponent<Button>() != null) return true;
            string n = go.name;
            if (n == "BackMain" || n == "SettlePanel" || n == "Replay" || n == "Back")
                return true;
        }
        return false;
    }

    void AimFromScreen(Vector3 screenPos)
    {
        var cam = Camera.main;
        if (cam == null || _ball == null) return;

        // 正交：屏幕点投到玩法平面 z=0
        var ray = cam.ScreenPointToRay(screenPos);
        var plane = new Plane(Vector3.forward, _root != null ? _root.position : Vector3.zero);
        if (!plane.Raycast(ray, out float enter)) return;
        var world = ray.GetPoint(enter);
        var local = _root != null ? _root.InverseTransformPoint(world) : world;
        var from = _ball.localPosition;
        var dir = new Vector2(local.x - from.x, local.y - from.y);
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        // 相对 +X：0 右、90 上、180 左；限制在 5~175
        float fromX = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (fromX < 0f) fromX = 0f; // 下半区抬到水平
        fromX = Mathf.Clamp(fromX, AimMinDegFromX, AimMaxDegFromX);
        _aimDeg = AimFromXToDeg(fromX);
    }