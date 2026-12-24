M = dict(gender=1.0, muscle=0.6, weight=0.45, height=0.55, proportions=0.9)
F = dict(gender=0.0, muscle=0.5, weight=0.42, height=0.5, proportions=0.9)
def b(base, **kw): d = dict(base); d.update(kw); return d
R = lambda c, a, f: {'caucasian': c, 'asian': a, 'african': f}
# suit, shoes, hair, brows, lashes. Body numbers must match the clips' skeletons in the old files: don't change them.
LOOKS = {
 'Casual2_Female': dict(body=b(F, race=R(.5, .2, .3)), suit='female_casualsuit01', shoes='shoes05', hair='long01', brow='007'),
 'Casual2_Male': dict(body=b(M), suit='male_casualsuit06', shoes='shoes05', hair='short02', brow='001'),
 'Casual3_Female': dict(body=b(F, muscle=0.6, race=R(.3, .2, .5)), suit='male_casualsuit02', shoes='shoes05', hair='ponytail01', brow='006'),
 'Casual3_Male': dict(body=b(M, muscle=0.7, race=R(.2, .2, .6)), suit='male_casualsuit02', shoes='shoes05', hair='afro01', brow='008'),
 'Casual_Male': dict(body=b(M, weight=0.55, race=R(.5, .1, .4)), suit='male_casualsuit01', shoes='shoes01', hair='short01', brow='001'),
 'Suit_Female': dict(body=b(F, race=R(.4, .5, .1)), suit='male_elegantsuit01', shoes='shoes03', hair='bob02', brow='005'),
 'Suit_Male': dict(body=b(M, height=0.6), suit='male_elegantsuit01', shoes='shoes03', hair='short04', brow='004'),
 'OldClassy_Female': dict(body=b(F, age=0.8, weight=0.55), suit='female_elegantsuit01', legs='male_elegantsuit01', shoes='shoes03', hair='short03', brow='011', old=True),
 'Worker_Female': dict(body=b(F, muscle=0.65), suit='male_worksuit01', shoes='shoes01', hair='braid01', brow='007'),
 'Casual_Bald': dict(body=b(M, weight=0.5, muscle=0.65, race=R(.4, .2, .4)), suit='male_casualsuit05', shoes='shoes01', hair=None, brow='012'),
 'Chef_Female': dict(body=b(F), suit='male_casualsuit03', shoes='shoes01', hair='ponytail01', brow='005'),
 'Doctor_Female_Young': dict(body=b(F, race=R(.4, .3, .3)), suit='male_casualsuit05', shoes='shoes05', hair='long01', brow='006'),
}
BROWS = ['001', '004', '005', '006', '007', '008', '011', '012']
def zones(suit, uv, z):
    """Which piece of the outfit a patch of cloth is, by where it lies on the picture and the body."""
    u, v = uv
    if suit == 'male_elegantsuit01':
        if v < .53 and u < .75 and z < .9: return 'Pants'
        return 'Under' if .32 < u < .50 and (v > .8 or u < .395) else 'Top'
    if suit == 'male_worksuit01': return 'Top' if .33 < u < .67 and v > .67 else 'Pants'
    if suit == 'male_casualsuit05':
        if z < .7: return 'Pants'
        return 'Under' if (.58 < u < .69 and v > .8) or (.89 < u and .5 < v < .7) or (.68 < u < .73 and .37 < v < .44) or (u < .12 and v > .78) else 'Top'
    return 'Pants' if z < .9 else 'Top'
