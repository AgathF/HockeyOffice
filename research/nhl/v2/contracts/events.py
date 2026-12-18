"""Manually checked event windows. Numbers are integer USD; None is unknown."""
# Start-season obligations and deferred extensions stay separate.
# id : (club, July date, last season start, AAV, cap hit, published cash by year, URL suffix)
EXTENSIONS = {
    "8481524": ("CHI", 1, 2032, 12500000, 12500000, [], "blackhawks/news/release-blackhawks-sign-bowen-byram-to-six-year-contract-extension"),
    "8480002": ("NJD", 1, 2031, 11700000, None, [14500000, 14500000, 12100000, 8700000, 8700000],
                "devils/news/topic/press-releases/hischier-agrees-to-terms-on-contract-extension-release-7-1-26"),
    "8484984": ("MTL", 1, 2034, 9150000, None, [], "canadiens/news/topic/personnel-moves/eight-year-contract-extension-for-ivan-demidov-july-1-2026"),
    "8482487": ("MTL", 2, 2029, 5357575, None, [], "canadiens/news/three-year-contract-extension-for-jakub-dobes-july-2-2026"),
    "8480185": ("FLA", 1, 2034, None, None, [], "panthers/news/florida-panthers-agree-to-terms-with-forward-eetu-luostarinen-on-eight-year-contract-extension"),
    "8483771": ("FLA", 1, 2028, None, None, [], "panthers/news/florida-panthers-agree-to-terms-with-forward-sandis-vilmanis-on-a-two-year-contract-extension"),
    "8478435": ("PHI", 2, 2031, 5500000, None, [], "news/dan-vladar-signs-five-year-contract-with-philadelphia-flyers"),
    "8482159": ("PHI", 7, 2034, 7100000, None, [], "news/tyson-foerster-signs-eight-year-contract-with-philadelphia-flyers"),
    "8478507": ("UTA", 21, 2034, 6750000, None, [], "utah/news/utah-signs-john-marino-to-eight-year-contract-extension-release-7-21-26"),
    "8484801": ("SJS", 29, 2031, 18800000, None, [], "sharks/news/sharks-sign-forward-macklin-celebrini-to-a-five-year-contract-extension"),
    "8478438": ("PIT", 31, 2029, 4650000, None, [], "news/penguins-sign-tommy-novak-to-a-three-year-contract-extension"),
}

# A retrospective description of terms already signed at the cutoff.
OILERS = "https://dailyhive.com/edmonton/oilers-players-with-no-move-no-trade-clauses"
PROTECTION = {
    "8478402": [(2026, 2027, "NMC", None)],
    "8477934": [(2026, 2032, "NMC", None)],
    "8475786": [(2026, 2026, "M-NTC", 8), (2027, 2027, "M-NTC", 10)],
    "8476454": [(2026, 2028, "NMC", None)],
    "8480803": [(2027, 2028, "NMC", None)],
    "8475218": [(2026, 2028, "NMC", None)],
    "8478013": [(2026, 2029, "NMC", None), (2030, 2032, "M-NTC", 15)],
    "8477450": [(2026, 2028, "NMC", None), (2029, 2030, "M-NTC", 16)],
    "8476473": [(2026, 2028, "NMC", None), (2029, 2030, "M-NTC", 16)],
    "8478854": [(2026, 2027, "NTC", None), (2028, 2030, "M-NTC", 10)],
    "8479365": [(2026, 2028, "NMC", None), (2029, 2030, "M-NTC", 10), (2031, 2032, "M-NTC", 20)],
    "8477465": [(2026, 2027, "M-NTC", 12)],
    "8475883": [(2026, 2026, "NMC|M-NTC", 15)],
    "8481617": [(2028, 2028, "M-NTC", 10)],
    "8477406": [(2026, 2026, "M-NTC", 10)],
}
CHANGE_DATE = {("8478013", 2029): "2030-06-16", ("8477450", 2028): "2029-06-15", ("8476473", 2028): "2029-06-15"}
CARLO = "https://www.nhl.com/bruins/news/boston-bruins-acquire-fraser-minten-2026-first-round-draft-pick-and-2025-fourth-round-draft-pick-from-toronto-maple-leafs"
MCDAVID = "https://puckpedia.com/signing/10145"
RANTANEN = "https://thestanleycap.com/players/mikko-rantanen-8478420"

# Gaps where the dated agreement was not observed directly in the December payroll.
# Average, cap, guaranteed salary, signing cash, minor rate, source, applicable supplement.
MANUAL = {
    "8483756": (905000, 905000, 850000, 92500, 82500, "https://puckpedia.com/signing/9629", None),
    "8484417": (1075000, 1075000, 922500, 102500, 82500, "https://puckpedia.com/signing/10313", None),
    "8480800": (7850000, 7850000, 8250000, 0, None,
                "https://www.dailyfaceoff.com/news/vancouver-canucks-sign-rfas-elias-pettersson-quinn-hughes", None),
    "8481030": (800000, None, 850000, 0, None,
                "https://www.nhl.com/penguins/news/penguins-re-sign-defenseman-jack-st-ivany-to-a-three-year-contract", None),
    "8483083": (850000, 850000, 850000, 0, None,
                "https://www.dailyfaceoff.com/news/edmonton-oilers-sign-connor-ungar-one-year-two-way-contract-nhl-news", None),
    "8484834": (850000, 850000, 850000, 0, 150000, "https://www.nhl.com/devils/news/steeves-re-signed-release-7-6-26", None),
    "8484906": (850000, 850000, 850000, 0, None,
                "https://www.nhl.com/blackhawks/news/topic/roster-moves/release-blackhawks-sign-dylan-anhorn-and-connor-mackey-to-two-way-contracts", None),
    "8485166": (850000, 850000, 850000, 0, None,
                "https://www.nhl.com/blackhawks/news/release-blackhawks-sign-dillon-boucher-and-connor-mylymok-to-two-way-contracts", None),
    "8485490": (875000, 875000, 850000, 0, 100000, "https://www.cap-space.com/person/joey-larson-22908", None),
    "8485509": (850000, 850000, 850000, 0, 360000,
                "https://www.dailyfaceoff.com/news/edmonton-oilers-sign-atro-leppanen-one-year-two-way-contract-extension-nhl-ahl-bakersfield", None),
    "8486104": (1075000, 1075000, 922500, 102500, 87500, "https://www.thestanleycap.com/players/oliver-suvanto-8486104", 250000),
}
ANDERSEN = "https://oilersnation.com/news/edmonton-oilers-sign-goaltender-frederik-andersen-one-year-contract-details"
