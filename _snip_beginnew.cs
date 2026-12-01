        TickFlyDrops();
        TickTrash();
        TickAmbientBubbles();
        TickBallSquash(Time.deltaTime);
        UpdatePegLabels();
        RefreshVideoButtons();

        bool settleOpen = _settleRoot != null && _settleRoot.activeSelf;
        if (!_flying && !_settling && !settleOpen)
        {
            HandleAimInput();
            UpdateAimLine();
        }

        UpdateCargoLabel();
        RefreshSideHud();

        if (_hud != null)
        {
            if (settleOpen)
                _hud.text = "本场结算";
            else if (_settling)
                _hud.text = "结算中 · 水滴飞向左下";
            else if (_flying)
                _hud.text = "回合 " + _round + " · 泡内 " + _cargo + " · 场上球 " + AliveFlyerCount();
            else if (_ballsLeft <= 0)
                _hud.text = "本场结束 · 得分 " + _score;
            else
                _hud.text = "剩余 " + _ballsLeft + "/" + BallsMax + " · 拖动瞄准 · 可看视频+1";
        }
    }

    void BeginNewRun()
    {
        _ballsLeft = BallsPerRun;
        _shotsUsed = 0;
        _videoBonusUsed = 0;
        _score = 0;
        _cargo = 0;
        _round = 0;
        _settling = false;
        _flying = false;
        _waitingAllTop = false;
    }

    bool CanGrantVideoBall()
    {
        return _videoBonusUsed < VideoBonusMax
               && _shotsUsed + _ballsLeft < BallsMax;
    }

    int AliveFlyerCount()
    {
        int n = 0;
        for (int i = 0; i < _flyers.Count; i++)
            if (_flyers[i] != null && _flyers[i].Alive) n++;
        return n;
    }