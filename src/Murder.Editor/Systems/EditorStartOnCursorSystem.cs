using Bang;
using Bang.Components;
using Bang.Contexts;
using Bang.Systems;
using ImGuiNET;
using Murder.Assets.Save;
using Murder.Core;
using Murder.Core.Geometry;
using Murder.Core.Graphics;
using Murder.Core.Input;
using Murder.Editor.Attributes;
using Murder.Editor.Components;
using Murder.Editor.Core;
using Murder.Editor.ImGuiExtended;
using Murder.Editor.Services;
using Murder.Editor.Utilities;
using Murder.Services;
using Murder.Utilities;
using System.Numerics;
using System.Reflection.Emit;

namespace Murder.Editor.Systems
{
    [WorldEditor(startActive: false)]
    [OnlyShowOnDebugView]
    [DoNotPause]
    [Filter(ContextAccessorFilter.None)]
    public class EditorStartOnCursorSystem : IUpdateSystem, IMurderRenderSystem
    {
        private bool _pressedControl = false;

        /// <summary>
        /// Tracks tween for <see cref="_selectPosition"/>.
        /// </summary>
        private float _tweenStart;

        /// <summary>
        /// This is the position currently selected by the cursor.
        /// </summary>
        private Point? _selectPosition;

        /// <summary>
        /// Track existing save states that we can load a state from.
        /// </summary>
        private (Guid Guid, string Name)[]? _saveStateInfo = null;

        private string _newSaveFilter = string.Empty;

        public void Update(Context context)
        {
            MonoWorld world = (MonoWorld)context.World;

            _pressedControl = Game.Input.Down(MurderInputButtons.Ctrl);
            if (_pressedControl)
            {
                _tweenStart = Game.Now;
                _selectPosition = EditorCameraServices.GetCursorWorldPosition(world);
            }

            if (_pressedControl && Game.Input.Pressed(MurderInputButtons.RightClick))
            {
                Architect.EditorSettings.TestWorldPosition = _selectPosition;
                Architect.Instance.QueueStartPlayingGame(quickplay: false, startingScene: world.WorldAssetGuid);
            }
        }

        public void Draw(RenderContext render, Context context)
        {
            DrawSelectionTween(render);
            DrawStartHere(context.World);
        }

        private void DrawSelectionTween(RenderContext render)
        {
            if (_selectPosition is Point position)
            {
                float tween = Ease.ZeroToOne(Ease.BackOut, 2f, _tweenStart);
                if (tween == 1)
                {
                    _selectPosition = null;
                }
                else
                {
                    float expand = (1 - tween) * 2;

                    float startAlpha = .9f;
                    Color color = Game.Profile.Theme.HighAccent * (startAlpha - startAlpha * tween);

                    float size = 3 + expand;

                    RenderServices.DrawCircleOutline(render.DebugBatch, position, size, 10, color);
                }
            }
        }

        /// <summary>
        /// This draws and create a new empty entity if the user prompts.
        /// </summary>
        private bool DrawStartHere(World world)
        {
            EditorHook hook = world.GetUnique<EditorComponent>().EditorHook;
            if (hook.EditorMode == EditorHook.EditorModes.EditMode)
            {
                return false;
            }

            if (ImGui.BeginPopupContextItem("GameplayContextMenu", ImGuiPopupFlags.MouseButtonRight | ImGuiPopupFlags.NoReopen))
            { 
                hook.IsPopupOpen = true;
                var allSaves = Game.Data.GetAllSaves();
                if (allSaves.Count == 0)
                {
                    if (ImGui.Selectable("Start playing here"))
                    {
                        hook.Cursor = CursorStyle.Normal;

                        Architect.EditorSettings.TestWorldPosition = hook.LastCursorWorldPosition;
                        Architect.Instance.QueueStartPlayingGame(quickplay: false, startingScene: world.Guid());
                    }
                }
                else
                {
                    if (ImGui.Selectable("Start playing here (New save)"))
                    {
                        hook.Cursor = CursorStyle.Normal;

                        Architect.EditorSettings.TestWorldPosition = hook.LastCursorWorldPosition;
                        Architect.Instance.QueueStartPlayingGame(new StartPlayGameInfo
                        {
                            IsQuickplay = false,
                            SaveSlot = Game.Data.GetNextAvailableSlot(),
                            StartingScene = world.Guid()
                        });
                    }
                }

                _saveStateInfo ??= Architect.EditorData.GetAllAvailableStartGameFrom();

                if (Architect.EditorSettings.LastPlayedGameMode != Guid.Empty)
                {
                    string lastPlayedName = "Unknown";
                    bool found = false;
                    // Find the name of the last played game mode.
                    for (int i = 0; i < _saveStateInfo.Length; i++)
                    {
                        if (_saveStateInfo[i].Guid == Architect.EditorSettings.LastPlayedGameMode)
                        {
                            lastPlayedName = _saveStateInfo[i].Name;
                            found = true;
                            break;
                        }
                    }
                    if (found)
                    {
                        ImGui.PushStyleColor(ImGuiCol.Text, Game.Profile.Theme.Accent);

                        if (ImGui.Selectable($" {lastPlayedName}"))
                        {
                            hook.Cursor = CursorStyle.Normal;
                            Architect.EditorSettings.TestWorldPosition = hook.LastCursorWorldPosition;
                            Architect.Instance.QueueStartPlayingGame(new StartPlayGameInfo
                            {
                                IsQuickplay = false,
                                SaveSlot = Game.Data.GetNextAvailableSlot(),
                                StartingScene = world.Guid(),
                                LoadStateFrom = Architect.EditorSettings.LastPlayedGameMode
                            });
                        }
                        ImGui.PopStyleColor();
                    }
                    else
                    {
                        // This means the last played game mode is invalid, reset it.
                        Architect.EditorSettings.LastPlayedGameMode = Guid.Empty;
                    }
                }


                if (ImGui.BeginMenu("Start playing with save"))
                {
                    ImGui.Text("Select a save to start playing with...");

                    if (allSaves.Count > 0)
                    {
                        ImGui.Dummy(new Vector2(400, 0));
                        ImGui.Separator();

                        foreach (var save in allSaves.Keys)
                        {
                            if (ImGuiHelpers.MenuItem($"Slot {save}"))
                            {
                                hook.Cursor = CursorStyle.Normal;

                                Architect.EditorSettings.TestWorldPosition = hook.LastCursorWorldPosition;
                                Architect.Instance.QueueStartPlayingGame(new StartPlayGameInfo
                                {
                                    IsQuickplay = false,
                                    SaveSlot = save,
                                    StartingScene = world.Guid()
                                });
                            }
                        }
                    }

                    if (_saveStateInfo.Length > 0)
                    {
                        ImGui.Separator();
                        ImGui.SetNextItemWidth(-1);

                        // Only set focus on the first frame the menu appears
                        if (ImGui.IsWindowAppearing())
                        {
                            ImGui.SetKeyboardFocusHere();
                        }

                        ImGui.InputTextWithHint("##searchsavestates", "Search...", ref _newSaveFilter, 256);
                        ImGui.BeginChild("searchChild", new Vector2(-1, 500));
                        foreach ((Guid g, string name) in _saveStateInfo)
                        {
                            if (!string.IsNullOrWhiteSpace(_newSaveFilter) &&
                                !StringHelper.FuzzyMatch(_newSaveFilter, name))
                            {
                                continue;
                            }

                            bool isFavorite = Architect.EditorSettings.FavoriteAssets.Contains(g);
                            string label = (isFavorite ? " " : "") + name;

                            if (isFavorite)
                            {
                                ImGui.PushStyleColor(ImGuiCol.Text, Game.Profile.Theme.Yellow);
                            }

                            float availableWidth = ImGui.GetContentRegionAvail().X;
                            if (ImGuiHelpers.MenuItem(label))
                            {
                                hook.Cursor = CursorStyle.Normal;

                                Architect.EditorSettings.TestWorldPosition = hook.LastCursorWorldPosition;
                                Architect.Instance.QueueStartPlayingGame(new StartPlayGameInfo
                                {
                                    IsQuickplay = false,
                                    SaveSlot = Game.Data.GetNextAvailableSlot(),
                                    StartingScene = world.Guid(),
                                    LoadStateFrom = g
                                });

                                Architect.EditorSettings.LastPlayedGameMode = g;
                            }

                            bool isHovered = ImGui.IsItemHovered();

                            if (isFavorite)
                            {
                                Vector2 min = ImGui.GetItemRectMin();
                                Vector2 max = ImGui.GetItemRectMax();
                                var dl = ImGui.GetWindowDrawList();

                                dl.AddRect(min, max, Color.ToUint(Game.Profile.Theme.Yellow), 0, ImDrawFlags.RoundCornersAll);

                                ImGui.GetItemRectMax();
                                ImGui.PopStyleColor();
                            }

                            if (isHovered && ImGui.CalcTextSize(label).X > availableWidth)
                            {
                                ImGuiHelpers.HelpTooltip(name);
                            }
                        }
                        ImGui.EndChild();
                    }

                    ImGui.EndMenu();
                }

                ImGui.EndPopup();
            }
            else
            {
                hook.IsPopupOpen = false;
            }

            return true;
        }
    }
}