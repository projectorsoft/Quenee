using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D.UI;
using Queene.Gui.Chessboard;
using Queene.Gui.Session;
using System;
using System.Globalization;

namespace Queene.Gui.Panel
{
    /// <summary>
    /// The buttons and the list of moves on the right side of the board.
    /// MonoGame draws its frame, Myra the controls inside.
    /// </summary>
    public sealed class SidePanel
    {
        private const int Border = 5;
        private const int Padding = 16;
        private const int Spacing = 8;
        private const int ButtonHeight = 38;
        private const int NumberWidth = 48;
        private const int DropdownHeight = 300;

        private static readonly Color FrameColor = new(0x5A, 0x60, 0x6B);
        private static readonly Color Inside = new(48, 53, 63);
        private static readonly Color Text = Color.White;
        private static readonly Color DisabledText = new(130, 135, 145);

        private readonly GameSession _session;
        private readonly Opponents _opponents;
        private readonly Label _title = new() { Text = "Moves", TextColor = DisabledText };
        private readonly VerticalStackPanel _content = new() { Spacing = Spacing };
        private readonly ScrollViewer _scroll = new() { ShowHorizontalScrollBar = false };
        private readonly Grid _moves = new() { RowSpacing = 4 };
        private readonly Button _undo;
        private readonly Button _redo;
        private readonly Button _move;
        private readonly Button _stop;

        //the end of the list is known only after Myra has laid it out
        private bool _scrollToEnd;

        public SidePanel(Opponents opponents, GameSession session, Action showNewGame, Action showSetPosition)
        {
            _session = session;
            _opponents = opponents;

            var newGame = CreateButton("New game");
            newGame.Click += (_, _) => showNewGame();

            _undo = CreateButton("Undo");
            _undo.Click += (_, _) => opponents.Undo();

            _redo = CreateButton("Redo");
            _redo.Click += (_, _) => opponents.Redo();

            var history = new HorizontalStackPanel { Spacing = Spacing };
            StackPanel.SetProportionType(_undo, ProportionType.Part);
            StackPanel.SetProportionType(_redo, ProportionType.Part);
            history.Widgets.Add(_undo);
            history.Widgets.Add(_redo);

            _move = CreateButton("Computer move");
            _move.Click += (_, _) => opponents.MoveNow();

            _stop = CreateButton("Stop thinking");
            _stop.Click += (_, _) => opponents.StopThinking();

            var setPosition = CreateButton("Set FEN");
            setPosition.Click += (_, _) => showSetPosition();

            var depth = new ComboView { HorizontalAlignment = HorizontalAlignment.Stretch, DropdownMaximumHeight = DropdownHeight };

            for (var i = Opponents.MinDepth; i <= Opponents.MaxDepth; i++)
                depth.Widgets.Add(new Label { Text = i.ToString(CultureInfo.InvariantCulture) });

            depth.SelectedIndex = opponents.Depth - Opponents.MinDepth;
            depth.SelectedIndexChanged += (_, _) =>
            {
                if (depth.SelectedIndex is { } index)
                    opponents.Depth = Opponents.MinDepth + index;
            };

            var depthRow = new HorizontalStackPanel { Spacing = Spacing };
            depthRow.Widgets.Add(new Label { Text = "Computer depth", VerticalAlignment = VerticalAlignment.Center });
            StackPanel.SetProportionType(depth, ProportionType.Fill);
            depthRow.Widgets.Add(depth);

            _moves.ColumnsProportions.Add(new Proportion(ProportionType.Pixels, NumberWidth));
            _moves.ColumnsProportions.Add(new Proportion(ProportionType.Part, 1));
            _moves.ColumnsProportions.Add(new Proportion(ProportionType.Part, 1));
            _scroll.Content = _moves;
            StackPanel.SetProportionType(_scroll, ProportionType.Fill);

            _content.Widgets.Add(newGame);
            _content.Widgets.Add(history);
            _content.Widgets.Add(setPosition);
            _content.Widgets.Add(depthRow);
            _content.Widgets.Add(_move);
            _content.Widgets.Add(_stop);
            _content.Widgets.Add(new HorizontalSeparator());
            _content.Widgets.Add(_title);
            _content.Widgets.Add(_scroll);

            _session.Changed += Refresh;
            Refresh();
        }

        /// <summary>
        /// The controls, to be added to the desktop
        /// </summary>
        public Widget Controls => _content;

        public void SetBounds(Rectangle area)
        {
            area.Inflate(-(Border + Padding), -(Border + Padding));

            _content.Left = area.X;
            _content.Top = area.Y;
            _content.Width = area.Width;
            _content.Height = area.Height;
        }

        /// <summary>
        /// Draws the frame, inside of a begun sprite batch
        /// </summary>
        public static void DrawFrame(SpriteBatch spriteBatch, Shapes shapes, Rectangle area)
        {
            spriteBatch.Draw(shapes.Pixel, area, FrameColor);
            area.Inflate(-Border, -Border);
            spriteBatch.Draw(shapes.Pixel, area, Inside);
        }

        /// <summary>
        /// Called after the desktop is drawn
        /// </summary>
        public void AfterRender()
        {
            _title.Text = _opponents.IsThinking ? "Moves - computer is thinking..." : "Moves";
            SetEnabled(_move, _opponents.CanMoveNow);
            SetEnabled(_stop, _opponents.IsThinking);
            ScrollToEnd();
        }

        private void ScrollToEnd()
        {
            if (!_scrollToEnd)
                return;

            _scroll.ScrollPosition = _scroll.ScrollMaximum;
            _scrollToEnd = false;
        }

        private void Refresh()
        {
            SetEnabled(_undo, _opponents.CanUndo);
            SetEnabled(_redo, _opponents.CanRedo);

            _moves.Widgets.Clear();
            _moves.RowsProportions.Clear();

            var rows = _session.MoveRows;

            for (var i = 0; i < rows.Count; i++)
            {
                _moves.RowsProportions.Add(new Proportion(ProportionType.Auto));
                AddCell(rows[i].Number.ToString(CultureInfo.InvariantCulture) + ".", 0, i, DisabledText);
                AddCell(rows[i].White, 1, i, Text);
                AddCell(rows[i].Black, 2, i, Text);
            }

            _scrollToEnd = true;
        }

        private void AddCell(string text, int column, int row, Color color)
        {
            var label = new Label { Text = text, TextColor = color };
            Grid.SetColumn(label, column);
            Grid.SetRow(label, row);
            _moves.Widgets.Add(label);
        }

        private static Button CreateButton(string text) => new()
        {
            Content = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Height = ButtonHeight
        };

        //the default style shows no difference for a disabled button
        private static void SetEnabled(Button button, bool isEnabled)
        {
            button.Enabled = isEnabled;
            ((Label)button.Content).TextColor = isEnabled ? Text : DisabledText;
        }
    }
}
