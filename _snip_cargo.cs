    void UpdateCargoLabels()
    {
        if (Camera.main == null || _canvasRt == null) return;
        bool show = _flying || (!_settling && !_picking && !_placing && _ballsLeft > 0);
        for (int i = 0; i < _flyers.Count; i++)
        {
            var f = _flyers[i];
            if (f == null) continue;
            if (f.CargoLabel == null && f.Alive)
                EnsureFlyerCargoLabel(f);
            if (f.CargoLabel == null) continue;
            bool on = show && f.Alive && f.T != null && f.T.gameObject.activeSelf;
            f.CargoLabel.gameObject.SetActive(on);
            if (!on) continue;
            f.CargoLabel.text = f.Cargo.ToString();
            var sp = RectTransformUtility.WorldToScreenPoint(Camera.main, f.T.position);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, sp, null, out var local))
                f.CargoLabel.rectTransform.anchoredPosition = local;
        }

        // 瞄准待机：主球数字
        if (!_flying && !_settling && _ball != null && _cargoLabel != null)
        {
            bool aimShow = !_picking && !_placing && _ballsLeft > 0 && _ball.gameObject.activeSelf;
            _cargoLabel.gameObject.SetActive(aimShow);
            if (aimShow)
            {
                _cargoLabel.text = "0";
                var sp = RectTransformUtility.WorldToScreenPoint(Camera.main, _ball.position);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, sp, null, out var local))
                    _cargoLabel.rectTransform.anchoredPosition = local;
            }
        }
        else if (_cargoLabel != null && _flying)
        {
            // 飞行中主球用 Flyer.CargoLabel（指向同一 Text 或隐藏备用）
            _cargoLabel.gameObject.SetActive(false);
        }
    }

    void EnsureFlyerCargoLabel(Flyer f)
    {
        if (f == null || _canvasRt == null) return;
        if (f.CargoLabel != null) return;
        if (f.IsPrimary && _cargoLabel != null)
        {
            f.CargoLabel = _cargoLabel;
            return;
        }
        var t = MakeHudText(_canvasRt, "CargoSplit", "0", 56);
        t.alignment = TextAnchor.MiddleCenter;
        t.fontStyle = FontStyle.Bold;
        t.color = new Color(1f, 1f, 1f, 0.98f);
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = new Vector2(100f, 100f);
        f.CargoLabel = t;
    }