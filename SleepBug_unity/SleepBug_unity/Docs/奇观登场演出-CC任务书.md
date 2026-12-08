改「奇观登场演出」三件事，只动两个文件：Assets\Scripts\View\WonderSilhouetteField.cs 和 Assets\Scripts\Core\WonderDirector.cs。

一、尺寸 3.6 → 5.0（WonderSilhouetteField.cs）
1. CreateInternal 的 2D 分支：`float size = 3.6f - (entry.Level - 1) * 0.5f;` 改成 `float size = 5.0f - (entry.Level - 1) * 0.5f;`，即 L1=5.0、L2=4.5、L3=4.0、L4=3.5、L5=3.0。
2. BuildPrefabInternal 分支：Prefab 自带 1.6/2.1/2.6/3.1/3.6 五档，整只按 5.0/3.6 的比例放大：`go.transform.localScale = Vector3.one * (5.0f / 3.6f);`（约 1.389 倍，保留各奇观原有相对大小）。不要改 Prefab 文件本身。

二、整体上移（同一文件）
1. 旧逻辑：2D 用中心锚点 + yBelow 随机 1.8–4.0；Prefab 用底边 = (jelly.y - yBelow) - size/2，实际底边在 3.6–5.8m 下方，太低。
2. 新逻辑两条分支统一「底边锚定」：正式流程 yBelow = Random.Range(2.2f, 3.6f)；previewNear 保持原 Random.Range(1.0f, 2.0f)。底边 y = jelly.y - yBelow。
3. 2D 分支：Quad 是中心锚点，pos.y = (jelly.y - yBelow) + size * 0.5f。
4. Prefab 分支：根节点原点即贴图底边中心，pos.y = jelly.y - yBelow，不要再减 size*0.5。
5. 预期效果：相对旧版整体上移约 1.4–2.2m，5m 高剪影顶边大约在角色上方 1.4–2.8m。

三、Prefab 分支加透明渐入（同一文件）
1. 现状：该分支 _fading=false，整块直接出现，与文字卡不同步。
2. 实例化后收集 go.GetComponentsInChildren<Renderer>(true)，给每个 renderer 复制独立材质（逐槽位 new Material(sharedMaterials[i])），记下原 _Opacity（无此属性则回退 _BaseColor.a）。
3. 新增字段 _fadeMats、_fadeTargetOpacity；_fading=true、_fadeT=0。
4. 扩展现有 LateUpdate 的淡入逻辑：u = clamp01(_fadeT/FadeInDur)，smoothstep 后 _Opacity = 原值 * u（无 _Opacity 则改 _BaseColor.a），u>=1 结束；FadeInDur 仍 1.4s。
5. OnDestroy 里 Destroy 这些复制材质，避免泄漏。

四、文字与剪影同步（WonderDirector.cs）
1. EncounterRoutine 里把「等弹窗播完 + AfterToastGap 再生成剪影」改成「GrantAndToast 之后立刻生成剪影」，让剪影渐入与文字卡渐入同帧开始（文字卡 FadeIn 也是 1.4s，正好同步）。
2. 即：GrantAndToast(e); 之后直接 if (_follow != null) { var wf = WonderSilhouetteField.CreateBelow(_follow, e); _activeWonder = wf != null ? wf.gameObject : null; }。
3. 删掉 while (SurfaceWonder.IsBusy) yield return null; 和 AfterToastGap 那段等待；AfterToastGap 字段保留但不再使用，加注释说明已废弃。

五、收尾
1. 编译 0 error（Unity MCP refresh），不进 Play、不截图。
2. 在 Docs\工程工作记录.md 追加一条 2026-12-02 记录：奇观登场演出同步（文字卡与剪影同帧渐入）、剪影尺寸 L1 3.6→5.0（Prefab 按 5/3.6 比例放大）、底边锚定整体上移约 1.4–2.2m；涉及 WonderSilhouetteField.cs / WonderDirector.cs；验证状态=编译 0 error、待实机验收。
3. 回报：尺寸公式、yBelow 区间、渐入实现方式、编译结果。
