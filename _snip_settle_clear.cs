                            ApplyPegSkill(f, i, new Vector2(p.x, p.y), new Vector2(v.x, v.y),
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

            CollectTrashAt(f, p);

            f.Vel = new Vector2(v.x, v.y);
            f.T.localPosition = new Vector3(p.x, p.y, 0f);

            if (p.y + BallR >= ScoreWallY - ScoreWallHalfH)
                RetireFlyer(f);
        }

        for (int s = 0; s < pendingSplits.Count; s++)
            TrySpawnSplitFlyer(pendingSplits[s], pendingSplitVels[s]);

        // 等全部球触顶，且吸垃圾飞行动画结束，再结算
        if (_waitingAllTop && AliveFlyerCount() == 0 && !HasPendingSuckFlies())
        {
            _waitingAllTop = false;
            _flying = false;
            _aiming = false;
            if (_aimLine != null) _aimLine.gameObject.SetActive(false);
            BeginSettle();
        }
    }

    void ApplyPegSkill(Flyer f, int pegIndex, Vector2 pos, Vector2 vel,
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
            if (f != null) f.Cargo++;
            UpdateCargoLabels();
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
                BeginSuckTrashToBall(f);
                DimSuckPeg(pegIndex);
            }
        }
    }

    void BeginSuckTrashToBall(Flyer target)
    {
        if (target == null) return;
        EnsureAudio()?.PlayDrop(0.7f);
        for (int i = 0; i < _trash.Count; i++)
        {
            var tr = _trash[i];
            if (!tr.Alive || tr.T == null) continue;
            tr.Alive = false;
            tr.RespawnAt = Time.unscaledTime + Random.Range(2.8f, 4.8f);
            _trash[i] = tr;
            _suckFlies.Add(new SuckFly
            {
                T = tr.T,
                FromLocal = tr.T.localPosition,
                Target = target,
                T0 = Time.unscaledTime + Random.Range(0f, 0.12f),
                Arrived = false
            });
        }
    }

    void TickSuckFlies()
    {
        if (_suckFlies.Count == 0 || _root == null) return;
        for (int i = _suckFlies.Count - 1; i >= 0; i--)
        {
            var s = _suckFlies[i];
            if (s.Arrived || s.T == null)
            {
                _suckFlies.RemoveAt(i);
                continue;
            }
            float t = (Time.unscaledTime - s.T0) / SuckFlyDur;
            if (t < 0f) continue;

            Vector3 toLocal = s.FromLocal;
            if (s.Target != null && s.Target.T != null)
                toLocal = s.Target.T.localPosition;
            else if (_ball != null)
                toLocal = _ball.localPosition;

            if (t >= 1f)
            {
                s.Arrived = true;
                // 计入当前撞球；球已退休则进本发存池
                if (s.Target != null && s.Target.Alive)
                    s.Target.Cargo++;
                else
                    _cargoBanked++;
                s.T.gameObject.SetActive(false);
                UpdateCargoLabels();
                BurstHitSnow(toLocal);
                _suckFlies.RemoveAt(i);
                continue;
            }

            float u = 1f - (1f - t) * (1f - t);
            var p = Vector3.Lerp(s.FromLocal, toLocal, u);
            p.z = -0.05f;
            // 轻微弧线
            p.y += Mathf.Sin(t * Mathf.PI) * 0.35f;
            s.T.localPosition = p;
            float sc = Mathf.Lerp(1f, 0.35f, u);
            s.T.localScale = Vector3.one * (TrashR * 2f * sc * 0.9f);
            _suckFlies[i] = s;
        }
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
        _cargoBanked += f.Cargo;
        f.Cargo = 0;
        if (f.CargoLabel != null && !f.IsPrimary)
        {
            if (Application.isPlaying) Destroy(f.CargoLabel.gameObject);
            else DestroyImmediate(f.CargoLabel.gameObject);
            f.CargoLabel = null;
        }
        else if (f.CargoLabel != null)
            f.CargoLabel.gameObject.SetActive(false);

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
        UpdateCargoLabels();
    }

    void TrySpawnSplitFlyer(Vector2 localPos, Vector2 vel)
    {
        if (AliveFlyerCount() >= MaxFlyers || _root == null || _gel == null) return;
        var go = SleepBugPrims.Mesh("WaterBubbleSplit", SleepBugPrims.SphereMesh(), _gel);
        go.transform.SetParent(_root, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * (_ballBaseScale > 1e-4f ? _ballBaseScale : BallR * 2f);
        var flyer = new Flyer
        {
            T = go.transform,
            Vel = vel,
            RiseAccel = Buoyancy * 0.35f,
            Alive = true,
            IsPrimary = false,
            PegTouch = _pegs != null ? new bool[_pegs.Length] : null,
            Cargo = 0,
            CargoLabel = null
        };
        EnsureFlyerCargoLabel(flyer);
        _flyers.Add(flyer);
        EnsureAudio()?.PlayDrop(0.45f);
        UpdateCargoLabels();
    }

    void ClearFlyers(bool keepPrimary)
    {
        for (int i = 0; i < _flyers.Count; i++)
        {
            var f = _flyers[i];
            if (f == null) continue;
            if (f.CargoLabel != null && !f.IsPrimary)
            {
                if (Application.isPlaying) Destroy(f.CargoLabel.gameObject);
                else DestroyImmediate(f.CargoLabel.gameObject);
                f.CargoLabel = null;
            }
            if (f.IsPrimary && keepPrimary)
            {
                f.Cargo = 0;
                if (f.T != null) f.T.gameObject.SetActive(true);
                if (f.CargoLabel != null)
                {
                    f.CargoLabel.text = "0";
                    f.CargoLabel.gameObject.SetActive(true);
                }
                continue;
            }
            if (!f.IsPrimary && f.T != null)
            {
                if (Application.isPlaying) Destroy(f.T.gameObject);
                else DestroyImmediate(f.T.gameObject);
            }
        }
        _flyers.Clear();
        _suckFlies.Clear();
    }

    void CollectTrashAt(Flyer f, Vector3 ballLocal)
    {
        if (f == null) return;
        for (int i = 0; i < _trash.Count; i++)
        {
            var tr = _trash[i];
            if (!tr.Alive || tr.T == null) continue;
            float min = BallR + TrashR;
            if ((tr.Pos - new Vector2(ballLocal.x, ballLocal.y)).sqrMagnitude > min * min)
                continue;

            tr.Alive = false;
            tr.RespawnAt = Time.unscaledTime + Random.Range(1.2f, 2.8f);
            tr.T.gameObject.SetActive(false);
            _trash[i] = tr;

            f.Cargo++;
            BurstHitSnow(ballLocal);
            EnsureAudio()?.PlayDrop(0.55f);
            UpdateCargoLabels();
        }
    }

    void BeginSettle()
    {
        _settling = true;
        _flying = false;
        // 残留飞吸计入存池
        for (int i = 0; i < _suckFlies.Count; i++)
        {
            var s = _suckFlies[i];
            if (s.Arrived) continue;
            _cargoBanked++;
            if (s.T != null) s.T.gameObject.SetActive(false);
        }
        _suckFlies.Clear();

        ClearFlyers(keepPrimary: true);
        int pay = _cargoBanked;
        _cargoBanked = 0;
        int room = Mathf.Max(0, DropCap - _score);
        if (pay > room) pay = room;

        if (_ball != null)
        {
            BurstHitSnow(_ball.localPosition);
            _ball.gameObject.SetActive(false);
        }
        UpdateCargoLabels();

        if (pay <= 0)
        {
            FinishSettle();
            return;
        }

        Vector2 from = BallScreenAnchored();
        Vector2 to = DropIconAnchored();
        for (int i = 0; i < pay; i++)
        {
            float stagger = i * 0.05f;
            SpawnFlyDrop(from + Random.insideUnitCircle * 28f, to, stagger);
        }
    }