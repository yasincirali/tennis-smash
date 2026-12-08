// SkorTest'i mono ile koşturan giriş noktası (Skor.cs ve SkorTest.cs padel ile ortak dosyalar; onlara dokunmadan).
// T: padel test projesindeki yardımcının karşılığı (Dogru yanlışsa 1 döner ve iletiyi basar).
//   mcs -out:/tmp/skor.exe tool/unity_test/SkorKos.cs tool/unity_test/SkorTest.cs unity/TennisSmash/Assets/TennisSmash/Core/Skor.cs && mono /tmp/skor.exe
using System;
namespace TennisSmash.Test
{
    public static class T
    {
        public static int adet;
        public static int Dogru(bool kosul, string ileti) { adet++; if (kosul) return 0; Console.WriteLine("FAIL  " + ileti); return 1; }
    }
    public static class SkorKos
    {
        public static int Main() { int h = SkorTest.Kos(); Console.WriteLine("Skor: " + (T.adet - h) + "/" + T.adet + " geçti"); return h == 0 ? 0 : 1; }
    }
}
