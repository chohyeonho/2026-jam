using System;
using BeforeJam.VN;
using NUnit.Framework;

public class DialogueWrapTests
{
    const string Manager = "아, 마침 잘 왔다! 그 고양이 녀석이 백화점을 아주 난장판으로 만들어 놨더구나.";

    static Func<string, bool> UpTo(int letters) { return s => s.Length <= letters; }

    [Test]
    public void 한_줄에_들어가는_대사는_그대로다()
    {
        Assert.AreEqual(Manager, DialogueWrap.Wrap(Manager, UpTo(100)));
    }

    [Test]
    public void 넘치면_문장_끝에서_줄을_바꾼다()
    {
        Assert.AreEqual(
            "아, 마침 잘 왔다!\n그 고양이 녀석이 백화점을 아주 난장판으로 만들어 놨더구나.",
            DialogueWrap.Wrap(Manager, UpTo(40)));
    }

    [Test]
    public void 줄바꿈을_넣어도_글자_수는_같다()
    {
        Assert.AreEqual(Manager.Length, DialogueWrap.Wrap(Manager, UpTo(40)).Length);
    }

    [Test]
    public void 문장이_하나뿐이면_그대로_둔다()
    {
        string one = "그 고양이 녀석이 백화점을 아주 난장판으로 만들어 놨더구나.";
        Assert.AreEqual(one, DialogueWrap.Wrap(one, UpTo(10)));
    }

    [Test]
    public void 한_줄에_들어가는_문장들은_같은_줄에_둔다()
    {
        Assert.AreEqual("가. 나.\n다라마바사.", DialogueWrap.Wrap("가. 나. 다라마바사.", UpTo(8)));
    }

    [Test]
    public void 문장마다_넘치면_문장마다_줄을_바꾼다()
    {
        Assert.AreEqual("가나다라.\n마바사아?\n자차카타…", DialogueWrap.Wrap("가나다라. 마바사아? 자차카타…", UpTo(6)));
    }

    [Test]
    public void 닫는_따옴표_뒤에서_줄을_바꾼다()
    {
        Assert.AreEqual("\"어서 와!\"\n그가 말했다.", DialogueWrap.Wrap("\"어서 와!\" 그가 말했다.", UpTo(8)));
    }

    [Test]
    public void 쉼표나_낱말_사이에서는_나누지_않는다()
    {
        string text = "아, 마침 잘 왔다";
        Assert.AreEqual(text, DialogueWrap.Wrap(text, UpTo(3)));
    }

    [Test]
    public void 이미_줄바꿈이_든_글은_그대로다()
    {
        string text = "가나다.\n라마바. 사아자.";
        Assert.AreEqual(text, DialogueWrap.Wrap(text, UpTo(5)));
    }

    [Test]
    public void 빈_글은_그대로다()
    {
        Assert.AreEqual("", DialogueWrap.Wrap("", UpTo(5)));
        Assert.IsNull(DialogueWrap.Wrap(null, UpTo(5)));
    }
}
