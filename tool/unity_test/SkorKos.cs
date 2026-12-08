// SkorTest'i mono ile koşturan giriş noktası (Skor.cs ve SkorTest.cs padel ile ortak dosyalar; onlara dokunmadan).
//   mcs -out:/tmp/skor.exe tool/unity_test/SkorKos.cs tool/unity_test/SkorTest.cs unity/TennisSmash/Assets/TennisSmash/Core/Skor.cs && mono /tmp/skor.exe
public static class SkorKos { public static int Main() { return TennisSmash.Test.SkorTest.Kos(); } }
