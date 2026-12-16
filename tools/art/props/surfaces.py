"""UV layout for the shop-prop prints and surface samples. Pixel origin is upper left."""
PAINT = {
    'cream': 'deded1', 'porcelain': 'f1f0e6', 'seam': '393e3d', 'base': '27302e',
    'steel': '919c98', 'edge': 'bcc6c2', 'hole': '141c1b', 'liner': '303c3e',
    'general': '42504c', 'paper': '376caf', 'plastic': 'dea527', 'public': '127065',
    'kraft': 'bf925e', 'inner': '9f7047', 'flute': '815931', 'tape': 'd4af77',
    'tide': '27675f', 'pine': '194840', 'jade': '49887a', 'foam': 'e8e6d9',
    'ice': '488c9b', 'ink': '443f31', 'rubber': '242b2a', 'label': 'eee9da',
    'scarlet': 'bd4732', 'shadow': '707874', 'brass': 'ae8963', 'paperedge': 'd2cbb7',
    'graphite': '465251', 'pewter': '6d787b', 'sealtape': 'af8155', 'cold': '32637a',
}
PRINTS = ['general_mark', 'paper_mark', 'plastic_mark', 'public_mark',
          'dispatch', 'cold_chain', 'crate_id', 'handling']


def region(key):
    if key in PRINTS:
        i = PRINTS.index(key)
        return (512*(i % 4)+8, 512*(i//4)+8, 496, 320)
    i = list(PAINT).index(key)
    return 256*(i % 8)+5, 1024+256*(i//8)+5, 246, 246
