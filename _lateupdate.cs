    void LateUpdate()
    {
        if (!Application.isPlaying || !_flying || _ball == null) return;

        float dt = Time.deltaTime;
        var p = _ball.localPosition;
        var v = new Vector3(_vel.x, _vel.y, 0f);

        // Y：上升力做成加速度，带缓冲（慢慢爬到 Buoyancy，不是一发射就满）
        _riseAccel = Mathf.MoveTowards(_riseAccel, Buoyancy, BuoyancyRamp * dt);
        v.y += _riseAccel * dt;
        // 发射瞬间多余的向上速度慢慢掉，浮力加速度仍在爬
        float softCap = _riseAccel * 0.55f + 0.4f;
        if (v.y > softCap)
            v.y -= (v.y - softCap) * DragYExtra * dt;

        // X：减速（发射后水平力衰减）
        v.x *= Mathf.Exp(-DragX * dt);

        p += v * dt;

        // 左右墙
        float halfW = _boardW * 0.5f - BallR;
        if (p.x < -halfW)
        {
            p.x = -halfW;
            v.x = Mathf.Abs(v.x) * WallRestitution;
        }
        else if (p.x > halfW)
        {
            p.x = halfW;
            v.x = -Mathf.Abs(v.x) * WallRestitution;
        }

        // 底边不穿（水母上方）
        float floorY = 0.95f + BallR;
        if (p.y < floorY)
        {
            p.y = floorY;
            if (v.y < 0f) v.y = -v.y * 0.3f;
        }

        // 白圆柱：圆-圆碰撞 + 额外反弹力
        if (_pegs != null)
        {
            for (int i = 0; i < _pegs.Length; i++)
            {
                var c = _pegs[i].Pos;
                float min = BallR + _pegs[i].Radius;
                var d = new Vector2(p.x - c.x, p.y - c.y);
                float mag = d.magnitude;
                if (mag >= min)
                {
                    _pegs[i].Touching = false;
                    continue;
                }

                var n = mag < 1e-4f ? Vector2.up : d / mag;
                p.x = c.x + n.x * min;
                p.y = c.y + n.y * min;
                float vn = Vector2.Dot(new Vector2(v.x, v.y), n);
                if (vn < 0f)
                {
                    // 法线随机偏转，避免反弹方向死板
                    float jitterDeg = Random.Range(-BounceAngleJitterDeg, BounceAngleJitterDeg);
                    float rad = jitterDeg * Mathf.Deg2Rad;
                    float cs = Mathf.Cos(rad);
                    float sn = Mathf.Sin(rad);
                    var nJ = new Vector2(n.x * cs - n.y * sn, n.x * sn + n.y * cs).normalized;

                    float vnJ = Vector2.Dot(new Vector2(v.x, v.y), nJ);
                    // 反弹力度 -60%：用较低恢复系数代替完全弹性
                    v.x -= (1f + BounceRestitution) * vnJ * nJ.x;
                    v.y -= (1f + BounceRestitution) * vnJ * nJ.y;

                    // 每次「新接触」加一次随机冲量 + sfx_drop
                    if (!_pegs[i].Touching)
                    {
                        float boost = BounceBoost + Random.Range(-BounceBoostJitter, BounceBoostJitter);
                        var tangent = new Vector2(-nJ.y, nJ.x);
                        float side = Random.value < 0.5f ? -1f : 1f;
                        float kick = Random.Range(0.35f, 1f) * BounceTangentKick * side;
                        v.x += nJ.x * boost + tangent.x * kick;
                        v.y += nJ.y * boost + tangent.y * kick;
                        _pegs[i].Touching = true;
                        EnsureAudio()?.PlayDrop(0.55f); // 撞柱：固定 sfx_drop
                        BurstHitSnow(new Vector3(p.x, p.y, 0f));
                        // 按撞击法线方向压扁（力越大越扁）
                        PulseBallSquash(nJ, Mathf.Abs(vnJ), boost);
                    }

                    if (!_pegs[i].Hit)
                    {
                        _pegs[i].Hit = true;
                        FlashPeg(i);
                    }
                }
            }
        }

        _vel = new Vector2(v.x, v.y);
        _ball.localPosition = new Vector3(p.x, p.y, 0f);

        // 触碰隐藏得分墙 = 本回合结束
        if (p.y + BallR >= ScoreWallY - ScoreWallHalfH)
            EndRoundHitScoreWall();
    }