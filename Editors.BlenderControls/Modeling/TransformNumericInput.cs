using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Editors.BlenderControls.Modeling;

internal sealed class TransformNumericInput
{
    private const int MaxLength = 512;
    private readonly string[] _fields = ["", "", ""];
    private int _index;
    private int _caret;
    private bool _selectAll;
    private readonly bool[] _truncated = new bool[3];
    private int _fieldCount = 1;

    public bool Active { get; private set; }
    public bool ExpressionMode { get; private set; }

    public int FieldCount
    {
        get => _fieldCount;
        set
        {
            if (_fieldCount == value)
                return;
            if (value < _fieldCount)
            {
                Array.Fill(_fields, "", value, _fieldCount - value);
                Array.Clear(_truncated, value, _fieldCount - value);
            }
            _fieldCount = value;
            _index = Math.Min(_index, value - 1);
            _caret = Math.Min(_caret, _fields[_index].Length);
            _selectAll = false;
        }
    }

    public bool InsertText(string text, bool paste = false)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        if (text[0] == '=' || paste)
            Active = ExpressionMode = true;
        if (text[0] == '=')
            text = text[1..];
        if (text.Length == 0)
            return Active;
        if (!Active && !char.IsAsciiDigit(text[0]) && !".+-(".Contains(text[0]))
            return false;

        Active = true;
        if (text.Contains('('))
            ExpressionMode = true;

        // Preserve malformed input for correction. Reject a paste that exceeds the input limit.
        var field = _selectAll ? "" : _fields[_index];
        var caret = _selectAll ? 0 : _caret;
        if (_selectAll)
            _truncated[_index] = false;
        _selectAll = false;
        var available = MaxLength - field.Length;
        _truncated[_index] |= text.Length > available;
        var inserted = text[..Math.Min(available, text.Length)];
        _fields[_index] = field.Insert(caret, inserted);
        _caret = caret + inserted.Length;
        return true;
    }

    public bool Edit(Keys key, bool control, bool shift)
    {
        if (!Active)
            return false;
        var field = _fields[_index];
        switch (key)
        {
            case Keys.A when control:
                _selectAll = true;
                return true;
            case Keys.Tab:
                _index = (_index + (shift ? FieldCount - 1 : 1)) % FieldCount;
                _caret = _fields[_index].Length;
                _selectAll = true;
                return true;
            case Keys.Left:
                _caret = _selectAll ? 0 : Math.Max(0, _caret - 1);
                break;
            case Keys.Right:
                _caret = _selectAll ? field.Length : Math.Min(field.Length, _caret + 1);
                break;
            case Keys.Home:
                _caret = 0;
                break;
            case Keys.End:
                _caret = field.Length;
                break;
            case Keys.Back when field.Length == 0 && _fields.All(string.IsNullOrEmpty):
                Reset();
                return true;
            case Keys.Back:
            case Keys.Delete:
                if (_selectAll || control && key == Keys.Back)
                {
                    _fields[_index] = "";
                    _caret = 0;
                }
                else if (key == Keys.Back && _caret > 0)
                    _fields[_index] = field.Remove(--_caret, 1);
                else if (key == Keys.Delete && _caret < field.Length)
                    _fields[_index] = field.Remove(_caret, 1);
                _truncated[_index] = false;
                break;
            default:
                return false;
        }
        _selectAll = false;
        return true;
    }

    public bool TryGetValues(float neutral, out Vector3 values, out bool multiple)
    {
        values = new Vector3(neutral);
        multiple = false;
        var populated = false;
        for (var i = 0; i < FieldCount; i++)
        {
            if (_truncated[i])
                return false;
            var text = _fields[i];
            if (text.Length == 0)
                continue;
            populated = true;
            multiple |= i > 0;
            float value;
            if (ExpressionMode)
            {
                if (!TransformExpression.TryEvaluate(text, out value))
                    return false;
            }
            else if (!float.TryParse(text.Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out value) || !float.IsFinite(value))
                return false;

            if (i == 0) values.X = value;
            else if (i == 1) values.Y = value;
            else values.Z = value;
        }
        return populated || !ExpressionMode;
    }

    public string Display
    {
        get
        {
            var fields = _fields[..FieldCount];
            var active = fields[_index];
            fields[_index] = _selectAll ? "[" + active + "]" : "[" + active.Insert(_caret, "|") + "]";
            return (ExpressionMode ? "= " : "") + string.Join("  ", fields);
        }
    }

    public void Reset()
    {
        Active = ExpressionMode = _selectAll = false;
        Array.Clear(_truncated);
        _index = _caret = 0;
        Array.Fill(_fields, "");
    }
}
