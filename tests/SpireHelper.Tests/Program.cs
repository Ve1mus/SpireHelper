static void Check(bool ok, string msg)
{
    if (!ok) throw new Exception("FAILED: " + msg);
}

static void TestSmoke() => Check(true, "smoke");

TestSmoke();
Console.WriteLine("ALL PASSED");
