using System;
using System.Collections.Generic;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.TextMate;
using TextMateSharp.Grammars;
using TextMateSharp.Themes;
using TmFontStyle = TextMateSharp.Themes.FontStyle;

namespace EditNET.Views
{
    /// <summary>
    ///     Colors lines with a TextMate grammar on the UI thread, tokenizing on demand as lines are drawn.
    ///     For the single-threaded browser build, where TextMate's background tokenizer would block the page.
    /// </summary>
    internal sealed class SyncTextMateColorizer : GenericLineTransformer
    {
        private static readonly TimeSpan LineTimeLimit = TimeSpan.FromMilliseconds(500);

        private readonly TextView _textView;

        // end state of each line, valid for the first _validLines lines
        private readonly List<IStateStack?> _endStates = new();
        private int _validLines;

        private TextDocument? _document;
        private IGrammar? _grammar;
        private Theme? _theme;
        private Dictionary<int, IBrush> _brushes = new();

        public SyncTextMateColorizer(TextView textView) : base(null)
        {
            _textView = textView;
        }

        public void SetGrammar(IGrammar? grammar)
        {
            _grammar = grammar;
            Invalidate(0);
            _textView.Redraw();
        }

        public void SetTheme(Theme theme)
        {
            var brushes = new Dictionary<int, IBrush>();
            foreach (string color in theme.GetColorMap())
                brushes[theme.GetColorId(color)] = new ImmutableSolidColorBrush(Color.Parse(color));
            _theme = theme;
            _brushes = brushes;
            _textView.Redraw();
        }

        protected override void TransformLine(DocumentLine line, ITextRunConstructionContext context)
        {
            if (_grammar == null || _theme == null)
                return;

            TrackDocument(context.Document);

            int index = line.LineNumber - 1;
            while (_validLines < index)
                Tokenize(context.Document.GetLineByNumber(_validLines + 1));

            foreach (IToken token in Tokenize(line))
            {
                int length = Math.Min(token.EndIndex, line.Length) - token.StartIndex;
                if (length <= 0 || token.Scopes.Count == 0)
                    continue;

                int foreground = 0, background = 0;
                TmFontStyle style = TmFontStyle.None;
                foreach (ThemeTrieElementRule rule in _theme.Match(token.Scopes))
                {
                    if (foreground == 0 && rule.foreground > 0) foreground = rule.foreground;
                    if (background == 0 && rule.background > 0) background = rule.background;
                    if (style == TmFontStyle.None && (int)rule.fontStyle > 0) style = rule.fontStyle;
                }

                SetTextStyle(line, token.StartIndex, length, Brush(foreground), Brush(background),
                    (style & TmFontStyle.Italic) != 0 ? Avalonia.Media.FontStyle.Italic : Avalonia.Media.FontStyle.Normal,
                    (style & TmFontStyle.Bold) != 0 ? FontWeight.Bold : FontWeight.Normal,
                    (style & TmFontStyle.Underline) != 0);
            }
        }

        // Tokenizes a line from the previous line's end state and records its own end state.
        private IToken[] Tokenize(DocumentLine line)
        {
            int index = line.LineNumber - 1;
            IStateStack? previous = index > 0 ? _endStates[index - 1] : null;
            string text = _document!.GetText(line.Offset, line.Length);
            ITokenizeLineResult result = _grammar!.TokenizeLine(text, previous, LineTimeLimit);

            if (index == _validLines)
            {
                if (_endStates.Count > index) _endStates[index] = result.RuleStack;
                else _endStates.Add(result.RuleStack);
                _validLines++;
            }

            return result.Tokens;
        }

        private IBrush? Brush(int colorId) => colorId > 0 && _brushes.TryGetValue(colorId, out IBrush? brush) ? brush : null;

        private void TrackDocument(TextDocument document)
        {
            if (ReferenceEquals(document, _document))
                return;
            if (_document != null)
                _document.Changed -= OnDocumentChanged;
            _document = document;
            _document.Changed += OnDocumentChanged;
            Invalidate(0);
        }

        private void OnDocumentChanged(object? sender, DocumentChangeEventArgs e)
        {
            Invalidate(_document!.GetLineByOffset(Math.Min(e.Offset, _document.TextLength)).LineNumber - 1);
            // an edit can change the state that later lines start from (an opened comment, say)
            _textView.Redraw();
        }

        private void Invalidate(int fromLine)
        {
            _validLines = Math.Min(_validLines, fromLine);
            if (_endStates.Count > _validLines)
                _endStates.RemoveRange(_validLines, _endStates.Count - _validLines);
        }
    }
}
