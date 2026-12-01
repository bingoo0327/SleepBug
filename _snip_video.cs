    void RefreshSideHud()
    {
        if (_scoreLabel != null)
            _scoreLabel.text = _score + "/" + DropCap;
        if (_ballsLabel != null)
            _ballsLabel.text = Mathf.Max(0, _ballsLeft) + "/" + BallsMax;
    }

    void UpdateCargoLabel()
    {
        if (_cargoLabel == null) return;
        _cargoLabel.text = _cargo.ToString();
        Transform follow = null;
        for (int i = 0; i < _flyers.Count; i++)
        {
            if (_flyers[i] != null && _flyers[i].Alive && _flyers[i].T != null)
            {
                follow = _flyers[i].T;
                break;
            }
        }
        if (follow == null && _ball != null && _ball.gameObject.activeSelf)
            follow = _ball;
        _cargoLabel.gameObject.SetActive(follow != null && (_flying || (!_settling && _ballsLeft > 0)));
        if (follow == null || Camera.main == null || _canvasRt == null) return;
        var sp = RectTransformUtility.WorldToScreenPoint(Camera.main, follow.position);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, sp, null, out var local))
            _cargoLabel.rectTransform.anchoredPosition = local;
    }

    void UpdatePegLabels()
    {
        if (_pegs == null || Camera.main == null || _canvasRt == null) return;
        for (int i = 0; i < _pegs.Length; i++)
        {
            if (_pegs[i].Label == null || _pegs[i].T == null) continue;
            var sp = RectTransformUtility.WorldToScreenPoint(Camera.main, _pegs[i].T.position);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, sp, null, out var local))
                _pegs[i].Label.rectTransform.anchoredPosition = local + new Vector2(0f, 36f);
        }
    }

    void RefreshPegLabel(int i)
    {
        if (_pegs == null || i < 0 || i >= _pegs.Length) return;
        if (_pegs[i].Label == null) return;
        if (_pegs[i].Skill == PegSkill.Suck)
            _pegs[i].Label.text = _pegs[i].SuckLeft.ToString();
    }