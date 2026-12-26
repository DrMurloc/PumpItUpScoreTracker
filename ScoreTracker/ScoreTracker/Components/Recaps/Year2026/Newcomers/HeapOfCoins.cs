namespace ScoreTracker.Web.Components.Recaps.Year2026.Newcomers;

public sealed record HeapOfCoins(IReadOnlyList<(RestingCoin Broad, RestingCoin Steep)> Coins)
{
    private const string BroadHeap = "460a23l0b44q0a25b0b45x0b3300a24g0r12g0a23x0r04z0s16i0a246171720b31w091380r05n0s13l1414q1a35b1722q0q07m0911e090" +
        "680s2250r3860b30w0912y1616s0s11l0q13t1l24d1q27e0q18s0b45x1820b0b4381o49d0a22f1a3531q36i1a47w0r074183110t31s182" +
        "9w0905p1s43z2428g0u4950t34p2747p1922o1t2ae0916a1u20i0u03g271aw0906w1r2211q35c292181d39q0s44a2m3be0902y280891f4" +
        "ad0u4bx0b38u1b30o1c27e1o0502q35z2a21h1v23p2p36n292b50q32b293ci0a29g1b37w1x342352342q2782740w1v35m2r44l320a01a0" +
        "bp0u2091o08o1v3d20a2at1721q2e3dm0a26d2q22k2s33f372991v3c80r1e60a24g3l45a371cs0r26y2q3bd1a28b2d4152e3af1m39t1q1" +
        "3s3n37r2g00f2632v3a3dc0r2er0b41z2w2c218062384fb091dw0r1b11q38z2d27i2w2513o21g2v1a62539m2c3ck1915m3n36m3712b3b0" +
        "812v1br1o2ee0r0fu090383p0d41a30n2q3454204o4418o2u3753b1gb0901o3d3dn170f40s23h430gu0b3cb1q1";

    private const string SteepHeap = "2e0b31t0a22x0903f0901a0912r0p00s090230q03y0a21j0r20a0902g1643a0s30z0p10g0q11u1724h0913v0u22z180500a20q1721a1e4" +
        "251p44e0s15j0903j1a22q1n1091g1461a2610901l1v14x0t10t1r33a1t42t272292b45s0p26k0a21p2d03v1q2152944p1a05d1430a202" +
        "750b44h1r32o2q26c0s23o281531m20l2h37q0a2382l31y2t11e2t35z182472818b0b36v0t12c3747i0t35m1l06l1910u3024x2521p3a1" +
        "32364761a38w0b33x2q35f2206a1q3830v40a2z29h0b44l2j0163h4213q32q3n28p0v33o3a45a2k26u1q10k3h37q1b15x2403b3r34f312" +
        "2g453a30a21i3z26k2947h1t34x2x0990u18f1d25t2m1an0a21w4e49u0r0473k30u3x0821u42f4q34t3h4304925i3340a3z2911b1772c4" +
        "b70a23t3x0ad0r1144c06c2s29m1718s1t3bs0b40m4f23j4d17s2c2ax0t41f4s3a61924l4136v2t12y4r05d3p3623a2444d31x5122f5a1" +
        "9e1n0cd0a28g2913h4x4bi0u27i2s00w4w16m391305b4992740b4z4cx0a29w1q154461ap1c1872r45x3s178360";

    private const string Digits = "0123456789abcdefghijklmnopqrstuvwxyz";
    private const int LettersOfACoin = 5;
    private const int Batches = 10;
    private const int SmallestBatch = 3;

    private static readonly double[] Sizes = [.88, .94, 1, 1.06, 1.12];

    private static readonly IReadOnlyList<(RestingCoin Broad, RestingCoin Steep)> All = Read(BroadHeap).Zip(Read(SteepHeap)).ToArray();

    public static int CoinsAtMost => All.Count;

    public static HeapOfCoins Of(int count)
    {
        return new HeapOfCoins(All.Take(count).ToArray());
    }

    public IEnumerable<(RestingCoin Broad, RestingCoin Steep)[]> InBatches()
    {
        return Coins.Chunk(Math.Max(SmallestBatch, (int)Math.Ceiling(Coins.Count / (double)Batches)));
    }

    public static (double Wide, double High) SizeOf(IEnumerable<RestingCoin> coins)
    {
        var all = coins.ToArray();
        return (all.Max(coin => coin.FromTheRight + coin.Size), all.Max(coin => coin.Height + coin.Size));
    }

    private static RestingCoin[] Read(string heap)
    {
        return heap.Chunk(LettersOfACoin).Select(coin => new RestingCoin(Number(coin[0], coin[1]), Number(coin[2], coin[3]),
            Sizes[coin[4] - '0'])).ToArray();
    }

    private static double Number(char high, char low)
    {
        return (Digits.IndexOf(high) * Digits.Length + Digits.IndexOf(low)) / 10d;
    }
}

public readonly record struct RestingCoin(double FromTheRight, double Height, double Size);
