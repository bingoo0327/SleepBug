    void LateUpdate()
    {
        if (!Application.isPlaying || !_flying || _settling) return;
        if (_flyers.Count == 0) return;

        float dt = Time.deltaTime;
        // 收集本帧要分裂的请求，避免遍历中改列表
        var pendingSplits = new List<Vector2>(2);
        var pendingSplitVels = new List<Vector2>(2);

        for (int fi = 0; fi < _flyers.Count; fi++)
        {
            var f = _flyers[fi];
            if (f == null || !f.Alive || f.T == null) continue;

            var p = f.T.localPosition;
            var v = new Vector3(f.Vel.x, f.Vel.y, 0f);

            f.RiseAccel = Mathf.MoveTowards(f.RiseAccel, Buoyancy, BuoyancyRamp * dt);
            v.y += f.RiseAccel * dt;
            float softCap = f.RiseAccel * 0.55f + 0.4f;
            if (v.y > softCap)
                v.y -= (v.y - softCap) * DragYExtra * dt;
            v.x *= Mathf.Exp(-DragX * dt);
            p += v * dt;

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

            float floorY = 0.95f + BallR;
            if (p.y < floorY)
            {
                p.y = floorY;
                if (v.y < 0f) v.y = -v.y * 0.3f;
            }

            if (_pegs != null)
            {
                if (f.PegTouch == null || f.PegTouch.Length != _pegs.Length)
                    f.PegTouch = new bool[_pegs.Length];

                for (int i = 0; i < _pegs.Length; i++)
                {
                    var c = _pegs[i].Pos;
                    float min = BallR + _pegs[i].Radius;
                    var d = new Vector2(p.x - c.x, p.y - c.y);
                    float mag = d.magnitude;
                    if (mag >= min)
                    {
                        f.PegTouch[i] = false;
                        continue;
                    }

                    var n = mag < 1e-4f ? Vector2.up : d / mag;
                    p.x = c.x + n.x * min;
                    p.y = c.y + n.y * min;
                    float vn = Vector2.Dot(new Vector2(v.x, v.y), n);
                    if (vn < 0f)
                    {
                        float jitterDeg = Random.Range(-BounceAngleJitterDeg, BounceAngleJitterDeg);
                        float rad = jitterDeg * Mathf.Deg2Rad;
                        float cs = Mathf.Cos(rad);
                        float sn = Mathf.Sin(rad);
                        var nJ = new Vector2(n.x * cs - n.y * sn, n.x * sn + n.y * cs).normalized;

                        float vnJ = Vector2.Dot(new Vector2(v.x, v.y), nJ);
                        v.x -= (1f + BounceRestitution) * vnJ * nJ.x;
                        v.y -= (1f + BounceRestitution) * vnJ * nJ.y;

                        if (!f.PegTouch[i])
                        {
                            float boost = BounceBoost + Random.Range(-BounceBoostJitter, BounceBoostJitter);
                            var tangent = new Vector2(-nJ.y, nJ.x);
                            float side = Random.value < 0.5f ? -1f : 1f;
                            float kick = Random.Range(0.35f, 1f) * BounceTangentKick * side;
                            v.x += nJ.x * boost + tangent.x * kick;
                            v.y += nJ.y * boost + tangent.y * kick;
                            f.PegTouch[i] = true;
                            EnsureAudio()?.PlayDrop(0.55f);
                            BurstHitSnow(new Vector3(p.x, p.y, 0f));
                            if (f.IsPrimary)
                                PulseBallSquash(nJ, Mathf.Abs(vnJ), boost);

                            ApplyPegSkill(i, f, new Vector2(p.x, p.y), new Vector2(v.x, v.y),
                                pendingSplits, pendingSplitVels);
                        }

                        if (!_pegs[i].Hit)
                        {
                            _pegs[i].Hit = true;
                            FlashPeg(i);
                        }
                    }
                }
            }

            CollectTrashAt(p);

            f.Vel = new Vector2(v.x, v.y);
            f.T.localPosition = new Vector3(p.x, p.y, 0f);

            if (p.y + BallR >= ScoreWallY - ScoreWallHalfH)
                RetireFlyer(f);
        }

        for (int s = 0; s < pendingSplits.Count; s++)
            TrySpawnSplitFlyer(pendingSplits[s], pendingSplitVels[s]);

        if (_waitingAllTop && AliveFlyerCount() == 0)
        {
            _waitingAllTop = false;
            _flying = false;
            _aiming = false;
            if (_aimLine != null) _aimLine.gameObject.SetActive(false);
            BeginSettle();
        }
    }

    void ApplyPegSkill(int pegIndex, Flyer f, Vector2 pos, Vector2 vel,
        List<Vector2> pendingSplits, List<Vector2> pendingSplitVels)
    {
        var skill = _pegs[pegIndex].Skill;
        if (skill == PegSkill.None) return;

        if (skill == PegSkill.Split)
        {
            if (AliveFlyerCount() + pendingSplits.Count >= MaxFlyers) return;
            var n = (pos - _pegs[pegIndex].Pos).normalized;
            if (n.sqrMagnitude < 1e-6f) n = Vector2.up;
            var tangent = new Vector2(-n.y, n.x);
            float side = Random.value < 0.5f ? -1f : 1f;
            var spawnPos = pos + tangent * (BallR * 2.2f * side);
            var spawnVel = vel + n * 0.6f + tangent * (0.9f * side);
            pendingSplits.Add(spawnPos);
            pendingSplitVels.Add(spawnVel);
            return;
        }

        if (skill == PegSkill.Drop)
        {
            _cargo++;
            UpdateCargoLabel();
            EnsureAudio()?.PlayDrop(0.65f);
            return;
        }

        if (skill == PegSkill.Suck)
        {
            if (_pegs[pegIndex].SuckDone) return;
            _pegs[pegIndex].SuckLeft = Mathf.Max(0, _pegs[pegIndex].SuckLeft - 1);
            RefreshPegLabel(pegIndex);
            if (_pegs[pegIndex].SuckLeft <= 0)
            {
                _pegs[pegIndex].SuckDone = true;
                SuckAllTrash();
                DimSuckPeg(pegIndex);
            }
        }
    }

    void SuckAllTrash()
    {
        int gained = 0;
        for (int i = 0; i < _trash.Count; i++)
        {
            var tr = _trash[i];
            if (!tr.Alive) continue;
            tr.Alive = false;
            tr.RespawnAt = Time.unscaledTime + Random.Range(2.5f, 4.5f);
            if (tr.T != null) tr.T.gameObject.SetActive(false);
            _trash[i] = tr;
            gained++;
        }
        if (gained <= 0) return;
        _cargo += gained;
        UpdateCargoLabel();
        EnsureAudio()?.PlayDrop(0.7f);
        if (_ball != null) BurstHitSnow(_ball.localPosition);
    }

    void DimSuckPeg(int i)
    {
        if (_pegs[i].Mr == null) return;
        var m = new Material(_pegs[i].Mat);
        var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
        c *= 0.35f;
        c.a = 0.35f;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        else m.color = c;
        _pegs[i].Mr.material = m;
        if (_pegs[i].Label != null)
            _pegs[i].Label.text = "0";
    }

    void RetireFlyer(Flyer f)
    {
        if (f == null || !f.Alive) return;
        f.Alive = false;
        if (f.T != null)
        {
            BurstHitSnow(f.T.localPosition);
            if (f.IsPrimary)
                f.T.gameObject.SetActive(false);
            else
            {
                if (Application.isPlaying) Destroy(f.T.gameObject);
                else DestroyImmediate(f.T.gameObject);
                f.T = null;
            }
        }
        _waitingAllTop = true;
    }

    void TrySpawnSplitFlyer(Vector2 localPos, Vector2 vel)
    {
        if (AliveFlyerCount() >= MaxFlyers || _root == null || _gel == null) return;
        var go = SleepBugPrims.Mesh("WaterBubbleSplit", SleepBugPrims.SphereMesh(), _gel);
        go.transform.SetParent(_root, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * _ballBaseScale;
        var flyer = new Flyer
        {
            T = go.transform,
            Vel = vel,
            RiseAccel = Buoyancy * 0.35f,
            Alive = true,
            IsPrimary = false,
            PegTouch = _pegs != null ? new bool[_pegs.Length] : null
        };
        _flyers.Add(flyer);
        EnsureAudio()?.PlayDrop(0.45f);
    }

    void ClearFlyers(bool keepPrimary)
    {
        for (int i = 0; i < _flyers.Count; i++)
        {
            var f = _flyers[i];
            if (f == null) continue;
            if (f.IsPrimary && keepPrimary)
            {
                if (f.T != null) f.T.gameObject.SetActive(true);
                continue;
            }
            if (!f.IsPrimary && f.T != null)
            {
                if (Application.isPlaying) Destroy(f.T.gameObject);
                else DestroyImmediate(f.T.gameObject);
            }
        }
        _flyers.Clear();
        if (keepPrimary && _ball != null)
        {
            _flyers.Add(new Flyer
            {
                T = _ball,
                Vel = Vector2.zero,
                RiseAccel = 0f,
                Alive = false,
                IsPrimary = true,
                PegTouch = null
            });
        }
    }