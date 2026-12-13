#region Purpose
// Known-answer vectors for the NWC crypto: NIP-44 v2 (paulmillr/nip44 vectors), NIP-04 (nostr-tools go-nostr vector), BIP-340 (bitcoin/bips test-vectors.csv), and NIP-01 event ids.
#endregion

#region Design
// Every expected value is copied from the published vector files, not produced by this code, so a
// pass means the implementation agrees with other Nostr and Bitcoin implementations. NIP-44 covers
// the conversation key, message keys, padding lengths, encrypt with a fixed nonce, decrypt, and the
// spec's rejected payloads (unknown version, bad MAC, bad padding). NIP-04 decrypts a go-nostr
// ciphertext and round-trips. BIP-340 signs with each vector's aux_rand and checks the verify
// column, including the invalid-key and invalid-signature rows. A NostrEvent signed here verifies,
// and changing its content or signer breaks it.
#endregion

namespace NwcCrypto_;

internal class Vectors
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Vectors>();

  public static Task Nip44_conversation_keys_match_vectors()
  {
    Convert.ToHexStringLower(Nip44Cipher.GetConversationKey(Convert.FromHexString("315e59ff51cb9209768cf7da80791ddcaae56ac9775eb25b6dee1234bc5d2268"), Convert.FromHexString("c2f9d9948dc8c7c38321e4b85c8558872eafa0641cd269db76848a6073e69133"))).ShouldBe("3dfef0ce2a4d80a25e7a328accf73448ef67096f65f79588e358d9a0eb9013f1");
    Convert.ToHexStringLower(Nip44Cipher.GetConversationKey(Convert.FromHexString("a1e37752c9fdc1273be53f68c5f74be7c8905728e8de75800b94262f9497c86e"), Convert.FromHexString("03bb7947065dde12ba991ea045132581d0954f042c84e06d8c00066e23c1a800"))).ShouldBe("4d14f36e81b8452128da64fe6f1eae873baae2f444b02c950b90e43553f2178b");

    return Task.CompletedTask;
  }

  public static Task Nip44_message_keys_match_vector()
  {
    (byte[] chaChaKey, byte[] chaChaNonce, byte[] hmacKey) = Nip44Cipher.MessageKeys(Convert.FromHexString("a1a3d60f3470a8612633924e91febf96dc5366ce130f658b1f0fc652c20b3b54"), Convert.FromHexString("e1e6f880560d6d149ed83dcc7e5861ee62a5ee051f7fde9975fe5d25d2a02d72"));
    Convert.ToHexStringLower(chaChaKey).ShouldBe("f145f3bed47cb70dbeaac07f3a3fe683e822b3715edb7c4fe310829014ce7d76");
    Convert.ToHexStringLower(chaChaNonce).ShouldBe("c4ad129bb01180c0933a160c");
    Convert.ToHexStringLower(hmacKey).ShouldBe("027c1db445f05e2eee864a0975b0ddef5b7110583c8c192de3732571ca5838c4");

    return Task.CompletedTask;
  }

  public static Task Nip44_padded_lengths_match_vectors()
  {
    Nip44Cipher.CalcPaddedLength(16).ShouldBe(32);
    Nip44Cipher.CalcPaddedLength(32).ShouldBe(32);
    Nip44Cipher.CalcPaddedLength(33).ShouldBe(64);
    Nip44Cipher.CalcPaddedLength(37).ShouldBe(64);
    Nip44Cipher.CalcPaddedLength(45).ShouldBe(64);
    Nip44Cipher.CalcPaddedLength(49).ShouldBe(64);
    Nip44Cipher.CalcPaddedLength(64).ShouldBe(64);
    Nip44Cipher.CalcPaddedLength(65).ShouldBe(96);
    Nip44Cipher.CalcPaddedLength(100).ShouldBe(128);
    Nip44Cipher.CalcPaddedLength(111).ShouldBe(128);
    Nip44Cipher.CalcPaddedLength(200).ShouldBe(224);
    Nip44Cipher.CalcPaddedLength(250).ShouldBe(256);
    Nip44Cipher.CalcPaddedLength(320).ShouldBe(320);
    Nip44Cipher.CalcPaddedLength(383).ShouldBe(384);
    Nip44Cipher.CalcPaddedLength(384).ShouldBe(384);
    Nip44Cipher.CalcPaddedLength(400).ShouldBe(448);
    Nip44Cipher.CalcPaddedLength(500).ShouldBe(512);
    Nip44Cipher.CalcPaddedLength(512).ShouldBe(512);
    Nip44Cipher.CalcPaddedLength(515).ShouldBe(640);
    Nip44Cipher.CalcPaddedLength(700).ShouldBe(768);
    Nip44Cipher.CalcPaddedLength(800).ShouldBe(896);
    Nip44Cipher.CalcPaddedLength(900).ShouldBe(1024);
    Nip44Cipher.CalcPaddedLength(1020).ShouldBe(1024);
    Nip44Cipher.CalcPaddedLength(65536).ShouldBe(65536);

    return Task.CompletedTask;
  }

  public static Task Nip44_encrypt_and_decrypt_match_vectors()
  {
    {
      byte[] conversationKey = Nip44Cipher.GetConversationKey(Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000001"), Convert.FromHexString(NostrKeys.GetPublicKeyHex(Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000002"))));
      Convert.ToHexStringLower(conversationKey).ShouldBe("c41c775356fd92eadc63ff5a0dc1da211b268cbea22316767095b2871ea1412d");
      Nip44Cipher.Encrypt(conversationKey, "a", Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000001")).ShouldBe("AgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABee0G5VSK0/9YypIObAtDKfYEAjD35uVkHyB0F4DwrcNaCXlCWZKaArsGrY6M9wnuTMxWfp1RTN9Xga8no+kF5Vsb");
      Nip44Cipher.Decrypt(conversationKey, "AgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABee0G5VSK0/9YypIObAtDKfYEAjD35uVkHyB0F4DwrcNaCXlCWZKaArsGrY6M9wnuTMxWfp1RTN9Xga8no+kF5Vsb").ShouldBe("a");
    }

    {
      byte[] conversationKey = Nip44Cipher.GetConversationKey(Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000002"), Convert.FromHexString(NostrKeys.GetPublicKeyHex(Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000001"))));
      Convert.ToHexStringLower(conversationKey).ShouldBe("c41c775356fd92eadc63ff5a0dc1da211b268cbea22316767095b2871ea1412d");
      Nip44Cipher.Encrypt(conversationKey, "\ud83c\udf55\ud83e\udec3", Convert.FromHexString("f00000000000000000000000000000f00000000000000000000000000000000f")).ShouldBe("AvAAAAAAAAAAAAAAAAAAAPAAAAAAAAAAAAAAAAAAAAAPSKSK6is9ngkX2+cSq85Th16oRTISAOfhStnixqZziKMDvB0QQzgFZdjLTPicCJaV8nDITO+QfaQ61+KbWQIOO2Yj");
      Nip44Cipher.Decrypt(conversationKey, "AvAAAAAAAAAAAAAAAAAAAPAAAAAAAAAAAAAAAAAAAAAPSKSK6is9ngkX2+cSq85Th16oRTISAOfhStnixqZziKMDvB0QQzgFZdjLTPicCJaV8nDITO+QfaQ61+KbWQIOO2Yj").ShouldBe("\ud83c\udf55\ud83e\udec3");
    }

    {
      byte[] conversationKey = Nip44Cipher.GetConversationKey(Convert.FromHexString("5c0c523f52a5b6fad39ed2403092df8cebc36318b39383bca6c00808626fab3a"), Convert.FromHexString(NostrKeys.GetPublicKeyHex(Convert.FromHexString("4b22aa260e4acb7021e32f38a6cdf4b673c6a277755bfce287e370c924dc936d"))));
      Convert.ToHexStringLower(conversationKey).ShouldBe("3e2b52a63be47d34fe0a80e34e73d436d6963bc8f39827f327057a9986c20a45");
      Nip44Cipher.Encrypt(conversationKey, "\u8868\u30dd\u3042A\u9dd7\u0152\u00e9\uff22\u900d\u00dc\u00df\u00aa\u0105\u00f1\u4e02\u3400\ud840\udc00", Convert.FromHexString("b635236c42db20f021bb8d1cdff5ca75dd1a0cc72ea742ad750f33010b24f73b")).ShouldBe("ArY1I2xC2yDwIbuNHN/1ynXdGgzHLqdCrXUPMwELJPc7s7JqlCMJBAIIjfkpHReBPXeoMCyuClwgbT419jUWU1PwaNl4FEQYKCDKVJz+97Mp3K+Q2YGa77B6gpxB/lr1QgoqpDf7wDVrDmOqGoiPjWDqy8KzLueKDcm9BVP8xeTJIxs=");
      Nip44Cipher.Decrypt(conversationKey, "ArY1I2xC2yDwIbuNHN/1ynXdGgzHLqdCrXUPMwELJPc7s7JqlCMJBAIIjfkpHReBPXeoMCyuClwgbT419jUWU1PwaNl4FEQYKCDKVJz+97Mp3K+Q2YGa77B6gpxB/lr1QgoqpDf7wDVrDmOqGoiPjWDqy8KzLueKDcm9BVP8xeTJIxs=").ShouldBe("\u8868\u30dd\u3042A\u9dd7\u0152\u00e9\uff22\u900d\u00dc\u00df\u00aa\u0105\u00f1\u4e02\u3400\ud840\udc00");
    }

    {
      byte[] conversationKey = Nip44Cipher.GetConversationKey(Convert.FromHexString("8f40e50a84a7462e2b8d24c28898ef1f23359fff50d8c509e6fb7ce06e142f9c"), Convert.FromHexString(NostrKeys.GetPublicKeyHex(Convert.FromHexString("b9b0a1e9cc20100c5faa3bbe2777303d25950616c4c6a3fa2e3e046f936ec2ba"))));
      Convert.ToHexStringLower(conversationKey).ShouldBe("d5a2f879123145a4b291d767428870f5a8d9e5007193321795b40183d4ab8c2b");
      Nip44Cipher.Encrypt(conversationKey, "ability\ud83e\udd1d\u7684 \u023a\u023e", Convert.FromHexString("b20989adc3ddc41cd2c435952c0d59a91315d8c5218d5040573fc3749543acaf")).ShouldBe("ArIJia3D3cQc0sQ1lSwNWakTFdjFIY1QQFc/w3SVQ6yvbG2S0x4Yu86QGwPTy7mP3961I1XqB6SFFTzqDZZavhxoWMj7mEVGMQIsh2RLWI5EYQaQDIePSnXPlzf7CIt+voTD");
      Nip44Cipher.Decrypt(conversationKey, "ArIJia3D3cQc0sQ1lSwNWakTFdjFIY1QQFc/w3SVQ6yvbG2S0x4Yu86QGwPTy7mP3961I1XqB6SFFTzqDZZavhxoWMj7mEVGMQIsh2RLWI5EYQaQDIePSnXPlzf7CIt+voTD").ShouldBe("ability\ud83e\udd1d\u7684 \u023a\u023e");
    }

    return Task.CompletedTask;
  }

  public static Task Nip44_rejects_invalid_payloads()
  {
    Nip44Cipher.Decrypt(Convert.FromHexString("ca2527a037347b91bea0c8a30fc8d9600ffd81ec00038671e3a0f0cb0fc9f642"), "#Atqupco0WyaOW2IGDKcshwxI9xO8HgD/P8Ddt46CbxDbrhdG8VmJdU0MIDf06CUvEvdnr1cp1fiMtlM/GrE92xAc1K5odTpCzUB+mjXgbaqtntBUbTToSUoT0ovrlPwzGjyp").ShouldBeNull("unknown encryption version");
    Nip44Cipher.Decrypt(Convert.FromHexString("cff7bd6a3e29a450fd27f6c125d5edeb0987c475fd1e8d97591e0d4d8a89763c"), "Agn/l3ULCEAS4V7LhGFM6IGA17jsDUaFCKhrbXDANholyySBfeh+EN8wNB9gaLlg4j6wdBYh+3oK+mnxWu3NKRbSvQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA").ShouldBeNull("invalid MAC");
    Nip44Cipher.Decrypt(Convert.FromHexString("5254827d29177622d40a7b67cad014fe7137700c3c523903ebbe3e1b74d40214"), "Anq2XbuLvCuONcr7V0UxTh8FAyWoZNEdBHXvdbNmDZHB573MI7R7rrTYftpqmvUpahmBC2sngmI14/L0HjOZ7lWGJlzdh6luiOnGPc46cGxf08MRC4CIuxx3i2Lm0KqgJ7vA").ShouldBeNull("invalid padding");

    return Task.CompletedTask;
  }

  public static Task Nip04_decrypts_go_nostr_vector_and_round_trips()
  {
    byte[] firstSecret = Convert.FromHexString("91ba716fa9e7ea2fcbad360cf4f8e0d312f73984da63d90f524ad61a6a1e7dbe");
    byte[] secondSecret = Convert.FromHexString("96f6fa197aa07477ab88f6981118466ae3a982faab8ad5db9d5426870c73d220");
    byte[] firstPubkey = Convert.FromHexString(NostrKeys.GetPublicKeyHex(firstSecret));
    byte[] secondPubkey = Convert.FromHexString(NostrKeys.GetPublicKeyHex(secondSecret));

    Nip04Cipher.Decrypt(secondSecret, firstPubkey, "zJxfaJ32rN5Dg1ODjOlEew==?iv=EV5bUjcc4OX2Km/zPp4ndQ==").ShouldBe("nanana");
    string ciphertext = Nip04Cipher.Encrypt(firstSecret, secondPubkey, "{\"method\":\"make_invoice\"}");
    ciphertext.ShouldContain("?iv=");
    Nip04Cipher.Decrypt(secondSecret, firstPubkey, ciphertext).ShouldBe("{\"method\":\"make_invoice\"}");
    Nip04Cipher.Decrypt(secondSecret, firstPubkey, "not-a-payload").ShouldBeNull();
    Nip04Cipher.Decrypt(secondSecret, firstPubkey, "zJxfaJ32rN5Dg1ODjOlEew==?iv=AAAAAAAAAAAAAAAAAAAAAA==").ShouldNotBe("nanana");

    return Task.CompletedTask;
  }

  public static Task Bip340_vectors_sign_and_verify()
  {
    Convert.ToHexString(NostrKeys.Sign(Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000003"), Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000000"), Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000000"))).ShouldBe("E907831F80848D1069A5371B402410364BDF1C5F8307B0084C55F1CE2DCA821525F66A4A85EA8B71E482A74F382D2CE5EBEEE8FDB2172F477DF4900D310536C0", "BIP-340 vector 0");
    NostrKeys.GetPublicKeyHex(Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000003")).ShouldBe("f9308a019258c31049344f85f89d5229b531c845836f99b08601f113bce036f9");
    NostrKeys.Verify(Convert.FromHexString("F9308A019258C31049344F85F89D5229B531C845836F99B08601F113BCE036F9"), Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000000"), Convert.FromHexString("E907831F80848D1069A5371B402410364BDF1C5F8307B0084C55F1CE2DCA821525F66A4A85EA8B71E482A74F382D2CE5EBEEE8FDB2172F477DF4900D310536C0")).ShouldBe(true, "BIP-340 vector 0");
    Convert.ToHexString(NostrKeys.Sign(Convert.FromHexString("B7E151628AED2A6ABF7158809CF4F3C762E7160F38B4DA56A784D9045190CFEF"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000001"))).ShouldBe("6896BD60EEAE296DB48A229FF71DFE071BDE413E6D43F917DC8DCF8C78DE33418906D11AC976ABCCB20B091292BFF4EA897EFCB639EA871CFA95F6DE339E4B0A", "BIP-340 vector 1");
    NostrKeys.GetPublicKeyHex(Convert.FromHexString("B7E151628AED2A6ABF7158809CF4F3C762E7160F38B4DA56A784D9045190CFEF")).ShouldBe("dff1d77f2a671c5f36183726db2341be58feae1da2deced843240f7b502ba659");
    NostrKeys.Verify(Convert.FromHexString("DFF1D77F2A671C5F36183726DB2341BE58FEAE1DA2DECED843240F7B502BA659"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("6896BD60EEAE296DB48A229FF71DFE071BDE413E6D43F917DC8DCF8C78DE33418906D11AC976ABCCB20B091292BFF4EA897EFCB639EA871CFA95F6DE339E4B0A")).ShouldBe(true, "BIP-340 vector 1");
    Convert.ToHexString(NostrKeys.Sign(Convert.FromHexString("C90FDAA22168C234C4C6628B80DC1CD129024E088A67CC74020BBEA63B14E5C9"), Convert.FromHexString("7E2D58D8B3BCDF1ABADEC7829054F90DDA9805AAB56C77333024B9D0A508B75C"), Convert.FromHexString("C87AA53824B4D7AE2EB035A2B5BBBCCC080E76CDC6D1692C4B0B62D798E6D906"))).ShouldBe("5831AAEED7B44BB74E5EAB94BA9D4294C49BCF2A60728D8B4C200F50DD313C1BAB745879A5AD954A72C45A91C3A51D3C7ADEA98D82F8481E0E1E03674A6F3FB7", "BIP-340 vector 2");
    NostrKeys.GetPublicKeyHex(Convert.FromHexString("C90FDAA22168C234C4C6628B80DC1CD129024E088A67CC74020BBEA63B14E5C9")).ShouldBe("dd308afec5777e13121fa72b9cc1b7cc0139715309b086c960e18fd969774eb8");
    NostrKeys.Verify(Convert.FromHexString("DD308AFEC5777E13121FA72B9CC1B7CC0139715309B086C960E18FD969774EB8"), Convert.FromHexString("7E2D58D8B3BCDF1ABADEC7829054F90DDA9805AAB56C77333024B9D0A508B75C"), Convert.FromHexString("5831AAEED7B44BB74E5EAB94BA9D4294C49BCF2A60728D8B4C200F50DD313C1BAB745879A5AD954A72C45A91C3A51D3C7ADEA98D82F8481E0E1E03674A6F3FB7")).ShouldBe(true, "BIP-340 vector 2");
    Convert.ToHexString(NostrKeys.Sign(Convert.FromHexString("0B432B2677937381AEF05BB02A66ECD012773062CF3FA2549E44F58ED2401710"), Convert.FromHexString("FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF"), Convert.FromHexString("FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF"))).ShouldBe("7EB0509757E246F19449885651611CB965ECC1A187DD51B64FDA1EDC9637D5EC97582B9CB13DB3933705B32BA982AF5AF25FD78881EBB32771FC5922EFC66EA3", "BIP-340 vector 3");
    NostrKeys.GetPublicKeyHex(Convert.FromHexString("0B432B2677937381AEF05BB02A66ECD012773062CF3FA2549E44F58ED2401710")).ShouldBe("25d1dff95105f5253c4022f628a996ad3a0d95fbf21d468a1b33f8c160d8f517");
    NostrKeys.Verify(Convert.FromHexString("25D1DFF95105F5253C4022F628A996AD3A0D95FBF21D468A1B33F8C160D8F517"), Convert.FromHexString("FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF"), Convert.FromHexString("7EB0509757E246F19449885651611CB965ECC1A187DD51B64FDA1EDC9637D5EC97582B9CB13DB3933705B32BA982AF5AF25FD78881EBB32771FC5922EFC66EA3")).ShouldBe(true, "BIP-340 vector 3");
    NostrKeys.Verify(Convert.FromHexString("D69C3509BB99E412E68B0FE8544E72837DFA30746D8BE2AA65975F29D22DC7B9"), Convert.FromHexString("4DF3C3F68FCC83B27E9D42C90431A72499F17875C81A599B566C9889B9696703"), Convert.FromHexString("00000000000000000000003B78CE563F89A0ED9414F5AA28AD0D96D6795F9C6376AFB1548AF603B3EB45C9F8207DEE1060CB71C04E80F593060B07D28308D7F4")).ShouldBe(true, "BIP-340 vector 4");
    NostrKeys.Verify(Convert.FromHexString("EEFDEA4CDB677750A420FEE807EACF21EB9898AE79B9768766E4FAA04A2D4A34"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("6CFF5C3BA86C69EA4B7376F31A9BCB4F74C1976089B2D9963DA2E5543E17776969E89B4C5564D00349106B8497785DD7D1D713A8AE82B32FA79D5F7FC407D39B")).ShouldBe(false, "BIP-340 vector 5");
    NostrKeys.Verify(Convert.FromHexString("DFF1D77F2A671C5F36183726DB2341BE58FEAE1DA2DECED843240F7B502BA659"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("FFF97BD5755EEEA420453A14355235D382F6472F8568A18B2F057A14602975563CC27944640AC607CD107AE10923D9EF7A73C643E166BE5EBEAFA34B1AC553E2")).ShouldBe(false, "BIP-340 vector 6");
    NostrKeys.Verify(Convert.FromHexString("DFF1D77F2A671C5F36183726DB2341BE58FEAE1DA2DECED843240F7B502BA659"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("1FA62E331EDBC21C394792D2AB1100A7B432B013DF3F6FF4F99FCB33E0E1515F28890B3EDB6E7189B630448B515CE4F8622A954CFE545735AAEA5134FCCDB2BD")).ShouldBe(false, "BIP-340 vector 7");
    NostrKeys.Verify(Convert.FromHexString("DFF1D77F2A671C5F36183726DB2341BE58FEAE1DA2DECED843240F7B502BA659"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("6CFF5C3BA86C69EA4B7376F31A9BCB4F74C1976089B2D9963DA2E5543E177769961764B3AA9B2FFCB6EF947B6887A226E8D7C93E00C5ED0C1834FF0D0C2E6DA6")).ShouldBe(false, "BIP-340 vector 8");
    NostrKeys.Verify(Convert.FromHexString("DFF1D77F2A671C5F36183726DB2341BE58FEAE1DA2DECED843240F7B502BA659"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000000123DDA8328AF9C23A94C1FEECFD123BA4FB73476F0D594DCB65C6425BD186051")).ShouldBe(false, "BIP-340 vector 9");
    NostrKeys.Verify(Convert.FromHexString("DFF1D77F2A671C5F36183726DB2341BE58FEAE1DA2DECED843240F7B502BA659"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("00000000000000000000000000000000000000000000000000000000000000017615FBAF5AE28864013C099742DEADB4DBA87F11AC6754F93780D5A1837CF197")).ShouldBe(false, "BIP-340 vector 10");
    NostrKeys.Verify(Convert.FromHexString("DFF1D77F2A671C5F36183726DB2341BE58FEAE1DA2DECED843240F7B502BA659"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("4A298DACAE57395A15D0795DDBFD1DCB564DA82B0F269BC70A74F8220429BA1D69E89B4C5564D00349106B8497785DD7D1D713A8AE82B32FA79D5F7FC407D39B")).ShouldBe(false, "BIP-340 vector 11");
    NostrKeys.Verify(Convert.FromHexString("DFF1D77F2A671C5F36183726DB2341BE58FEAE1DA2DECED843240F7B502BA659"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFEFFFFFC2F69E89B4C5564D00349106B8497785DD7D1D713A8AE82B32FA79D5F7FC407D39B")).ShouldBe(false, "BIP-340 vector 12");
    NostrKeys.Verify(Convert.FromHexString("DFF1D77F2A671C5F36183726DB2341BE58FEAE1DA2DECED843240F7B502BA659"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("6CFF5C3BA86C69EA4B7376F31A9BCB4F74C1976089B2D9963DA2E5543E177769FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFEBAAEDCE6AF48A03BBFD25E8CD0364141")).ShouldBe(false, "BIP-340 vector 13");
    NostrKeys.Verify(Convert.FromHexString("FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFEFFFFFC30"), Convert.FromHexString("243F6A8885A308D313198A2E03707344A4093822299F31D0082EFA98EC4E6C89"), Convert.FromHexString("6CFF5C3BA86C69EA4B7376F31A9BCB4F74C1976089B2D9963DA2E5543E17776969E89B4C5564D00349106B8497785DD7D1D713A8AE82B32FA79D5F7FC407D39B")).ShouldBe(false, "BIP-340 vector 14");

    return Task.CompletedTask;
  }

  public static Task Nostr_event_signs_and_verifies()
  {
    byte[] secretKey = Convert.FromHexString("d217c1ff2f8a65c3e3a1740db3b9f58b8c848bb45e26d00ed4714e4a0f4ceecf");
    List<IReadOnlyList<string>> tags = [["p", FakeNwcRelay.WalletPubkey], ["encryption", "nip44_v2"]];

    var nostrEvent = NostrEvent.Create(secretKey, 1617932115, 23194, tags, "Hello, \"world\"!\n");

    nostrEvent.PubKey.ShouldBe(NostrKeys.GetPublicKeyHex(secretKey));
    nostrEvent.Id.ShouldBe(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
      "[0,\"" + nostrEvent.PubKey + "\",1617932115,23194,[[\"p\",\"" + FakeNwcRelay.WalletPubkey + "\"],[\"encryption\",\"nip44_v2\"]],\"Hello, \\\"world\\\"!\\n\"]"))));
    nostrEvent.IsValid().ShouldBeTrue();
    using JsonDocument jsonDocument = JsonDocument.Parse(nostrEvent.ToJsonObject().ToJsonString());
    NostrEvent.TryRead(jsonDocument.RootElement)!.IsValid().ShouldBeTrue();
    (nostrEvent with { Content = "tampered" }).IsValid().ShouldBeFalse();
    (nostrEvent with { PubKey = FakeNwcRelay.WalletPubkey }).IsValid().ShouldBeFalse();

    return Task.CompletedTask;
  }
}
