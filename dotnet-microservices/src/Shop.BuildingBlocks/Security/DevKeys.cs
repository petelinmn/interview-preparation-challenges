namespace Shop.BuildingBlocks.Security;

/// <summary>
/// УЧЕБНАЯ пара ключей RSA для подписи JWT. Приватный ключ лежит в репозитории специально,
/// чтобы проект запускался без настройки. В боевой системе ключи берут из хранилища секретов,
/// а при Production-окружении проект откажется стартовать без своих ключей.
/// </summary>
public static class DevKeys
{
    public const string PublicPem = """
-----BEGIN PUBLIC KEY-----
MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAsWIB0hI60TUzGyHWugK2
5U3tnCPGaaaVJO0qQob2MY70rTexxWil9T0v/4rW6OROu4gMbBctEi7KueGh0RWR
wds5oo71h8h5H3aTNV/I9nISfiYuwcPR7xxOZvNUforMpuoRUBeTiM1cNazod72z
FXNOq9KHYGrU8SycNuzEA6Il7Gfj/VtQ82r78MsSsYwd4kqSG7OdWBdI7x7P0PFC
uLy+3LXvJWoM+PVjCI8quKEpZo4tPo2i6N6diY/5PhFVHjwjvZ0uHBJriQ6//sWH
8hh4A//jGD8F1TeEu3BvpRoWSnPrGPlhQquANS3Ca5SgL+fJY5BLDt1xfKV+1F8b
EQIDAQAB
-----END PUBLIC KEY-----
""";

    public const string PrivatePem = """
-----BEGIN PRIVATE KEY-----
MIIEvQIBADANBgkqhkiG9w0BAQEFAASCBKcwggSjAgEAAoIBAQCxYgHSEjrRNTMb
Ida6ArblTe2cI8ZpppUk7SpChvYxjvStN7HFaKX1PS//itbo5E67iAxsFy0SLsq5
4aHRFZHB2zmijvWHyHkfdpM1X8j2chJ+Ji7Bw9HvHE5m81R+isym6hFQF5OIzVw1
rOh3vbMVc06r0odgatTxLJw27MQDoiXsZ+P9W1DzavvwyxKxjB3iSpIbs51YF0jv
Hs/Q8UK4vL7cte8lagz49WMIjyq4oSlmji0+jaLo3p2Jj/k+EVUePCO9nS4cEmuJ
Dr/+xYfyGHgD/+MYPwXVN4S7cG+lGhZKc+sY+WFCq4A1LcJrlKAv58ljkEsO3XF8
pX7UXxsRAgMBAAECggEACwkA+j3MVzDPNL5IjqKl2HLeR/8RREga4fTXstMU3J0r
Q13yQyjZHz4+3s/XQh6W99N1S2GvOgD7d3AuKhTkkBn4dlCcvYVnJKISsyi59rv+
wsaTFNae+DhLd9vmOyedJvqrmE8ZLHLzLDstLKraaeiWIbobli/bPsRC1SdqY9vf
Ri7USLjzWulsgxyVM1Ihozq6PZ6W/PRuHPL/K0DRoE832gKIHNHozhQtO3ZUCExu
qlzyDcUFrTQYnD8a+Lhw1Ct/xwXzemZXc3TgtHysFpg5d7nfeZW7LPzgUXMQBZ13
KqymcoOkLSjb6DTheb60GOxyXEopyMVOUKC9T1vKQQKBgQDsYIdrnjnWtPamLspl
SXYJg5Bjct3ESJ3xHuyaCuBV7c3/PMAI6XvSmxevbELuEKBH1VHW1d6P4Z1AzBpJ
GKonCDGURS5W2oZlhuvwiIxOEFwaCHx923lDkukYNxlU4VuyaHB7a1KxyktWO0bd
HfxVN5cpxq3vzEaQoq4o0vHEsQKBgQDAG7yGfvdHOHbN4yZCv85ATMcqdFKchVez
Cb5XMX3ZN8mnSZnju1oxu97kCTO92GCC9OYiC3fkyxoJU5NTnwoTdt2JMqzkb3sY
bRe5zNVc3r3Utl5gWa6Qul87cz7YmtpaXIrpjMqArFrquDrRZBf4HIilJ6OqHq0R
qJo7KjHUYQKBgDB4ruxbmuKzYyy6xZg1kzXqO66Y/G7msTSjscL43f3g8PAZBgwN
zO1oDlhTq/njgOqaDNkwLB53FmcWM4GvxByS6o/MC++Vih/BphpB9fuAEVLpUJYC
boBz3MaxbclhGQuhrQcx/9gjcoVxTFvFbVwQNThE3KAi1ImOQoZuk1NRAoGBAKd3
Bk8QWytAs4AjJXVGkttGktAVevZq3tp6Ae0sfZJfqXAlHvuAlM2KAnEy/GHgP7Gp
HvxKlwdhbZ73thRNLZFuKwywmjrAW8QdRXN4df5xRXYqS/cd9qi/bsj6W6yiwPnI
dmfFjbnBhbfbRZrG8IYfCZc/CNMBzsj3+wrca3fBAoGAVohGVPMRO9Bqx8dMqpjS
XgYauBp0wIWdYRLwO2a29Wp2z+L6ymASEjId1dl7imDByMLfDzngm4LNtsIIEW5B
tIPMtAM+YlJBTC+7geoaslAHuC4x+tqAASdoIm2H79eXdAUreHZaN5SK8FQQYLMM
h9RvKciR6UvL8s+Mq+Cgo34=
-----END PRIVATE KEY-----
""";
}
