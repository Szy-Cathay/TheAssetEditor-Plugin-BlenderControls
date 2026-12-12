using Editors.BlenderControls.Modeling;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Test.BlenderControls;

public class TransformNumericTests
{
    [TestCase("2 + 3 * (4 - 1) / 2", 6.5f)]
    [TestCase("-2^2 + 2**3**2", 508f)]
    [TestCase("sin(pi/2) + cos(tau) + log(e)", 3f)]
    [TestCase("max(abs(-3), sqrt(16)) + pow(2, 3)", 12f)]
    [TestCase("math.round(1.256, 2) - 2.5e-1", 1.01f)]
    [TestCase("7//2 + 7%2", 4f)]
    public void ExpressionUsesBoundedArithmeticAndWhitelistedFunctions(string text, float expected)
    {
        Assert.That(TransformExpression.TryEvaluate(text, out var value), Is.True);
        Assert.That(value, Is.EqualTo(expected).Within(0.00001));
    }

    [TestCase("")]
    [TestCase("1e-")]
    [TestCase("2 + (3")]
    [TestCase("sqrt(-1)")]
    [TestCase("1/0")]
    [TestCase("min(1/0, 2)")]
    [TestCase("max(1,2,3,4,5,6,7,8,9)")]
    [TestCase("1.5e99")]
    [TestCase("pi = 2")]
    [TestCase("import(os)")]
    [TestCase("sin(0, 1)")]
    public void ExpressionRejectsIncompleteNonfiniteAndUnknownInputs(string text) =>
        Assert.That(TransformExpression.TryEvaluate(text, out _), Is.False);

    [Test]
    public void ExpressionRecursionAndInputLengthAreBounded()
    {
        Assert.That(TransformExpression.TryEvaluate(new string('(', 40) + "1" + new string(')', 40), out _), Is.False);
        Assert.That(TransformExpression.TryEvaluate(new string('1', 513), out _), Is.False);
    }

    [Test]
    public void NumberFieldsSupportCaretEditingTabAndReverseTab()
    {
        var input = new TransformNumericInput { FieldCount = 3 };
        Assert.That(input.InsertText("-2.5e-1"), Is.True);
        input.Edit(Keys.Tab, false, false);
        input.InsertText("24");
        input.Edit(Keys.Home, false, false);
        input.Edit(Keys.Delete, false, false);
        input.Edit(Keys.End, false, false);
        input.InsertText("2");
        input.Edit(Keys.Left, false, false);
        input.Edit(Keys.Back, false, false);
        input.Edit(Keys.Right, false, false);
        input.Edit(Keys.Tab, false, false);
        input.InsertText("+3");
        input.Edit(Keys.Tab, false, true);
        Assert.That(input.Display, Does.Contain("[2]"));

        Assert.That(input.TryGetValues(0, out var values, out var multiple), Is.True);
        Assert.That(multiple, Is.True);
        Assert.That(values, Is.EqualTo(new Vector3(-0.25f, 2, 3)));
    }

    [Test]
    public void ActiveFieldCanBeReplacedByPasteAndInvalidInputIsVisible()
    {
        var input = new TransformNumericInput { FieldCount = 2 };
        input.InsertText("10");
        input.Edit(Keys.A, control: true, shift: false);
        input.InsertText("sqrt(25)", paste: true);
        Assert.That(input.TryGetValues(1, out var result, out var multiple), Is.True);
        Assert.That(result, Is.EqualTo(new Vector3(5, 1, 1)));
        Assert.That(multiple, Is.False);
        input.Edit(Keys.Tab, false, false);
        input.InsertText("1e-", paste: true);
        Assert.That(input.Display, Does.Contain("1e-"));
        Assert.That(input.TryGetValues(1, out _, out _), Is.False);
        input.InsertText("2");
        Assert.That(input.TryGetValues(1, out result, out _), Is.True);
        Assert.That(result.Y, Is.EqualTo(0.01f).Within(0.000001));
    }

    [Test]
    public void OversizePasteBlocksConfirmationAndCanBeReplaced()
    {
        var input = new TransformNumericInput();
        input.InsertText(new string('0', 513), paste: true);
        Assert.That(input.TryGetValues(0, out _, out _), Is.False);
        input.Edit(Keys.A, true, false);
        input.InsertText("2");
        Assert.That(input.TryGetValues(0, out var result, out _), Is.True);
        Assert.That(result.X, Is.EqualTo(2));
    }

    [Test]
    public void EmptyExpressionBlocksConfirmationUntilCleared()
    {
        var input = new TransformNumericInput();
        input.InsertText("=");
        Assert.That(input.TryGetValues(0, out _, out _), Is.False);
        input.Edit(Keys.Back, false, false);
        Assert.That(input.Active, Is.False);
    }
}
