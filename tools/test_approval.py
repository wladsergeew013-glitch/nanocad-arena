from copy import deepcopy
from desktop_sign import approved, OWNER_ID, REPO

code = "0123456789ABCDEF" * 2
event = dict(action="created", repository=dict(full_name=REPO), issue=dict(title="[Intercept] " + code),
             sender=dict(id=OWNER_ID), comment=dict(user=dict(id=OWNER_ID), body="/approve " + code))
assert approved(event) == code
for key, value in [("sender", dict(id=1)), ("action", "edited"),
                   ("issue", dict(title="[Intercept] " + "A" * 32)),
                   ("issue", dict(title=event["issue"]["title"], pull_request={})),
                   ("comment", dict(user=dict(id=1), body="/approve " + code)),
                   ("comment", dict(user=dict(id=OWNER_ID), body="/approve " + code + " extra"))]:
    invalid = deepcopy(event)
    invalid[key] = value
    try:
        approved(invalid)
    except ValueError:
        continue
    raise AssertionError(key)
print("PASS owner, device, comment, issue and PR checks")
