#!/usr/bin/env python3
"""Generates mock W-2 PDFs (tax years 2025 and 2026) for the demo users, plus manifest.json.

Everything here is fictional: names, employers, addresses, and SSNs (which start with 9, so they can never
belong to a real person). Every page is marked as mock data. Run:  pip install reportlab && python generate_w2s.py

Outputs (next to this script):
  <year>/<user>-<role>-<last>-W2-<year>.pdf   one file per employee per year (Copy B + Copy 2)
  manifest.json                               ground truth for every PDF, for parser tests
  personas.json                               the people and jobs behind the PDFs

The numbers are deterministic. Federal withholding is a rough annualised estimate, not the tax engine's output.
"""
import json
import os
import zlib
from pathlib import Path

from reportlab.lib.pagesizes import letter
from reportlab.pdfgen import canvas

HERE = Path(__file__).parent
YEARS = [2025, 2026]
RAISE = {2026: 1.03}  # salary growth applied to the 2025 salary

SS_WAGE_BASE = {2025: 176_100, 2026: 184_500}
K401_LIMIT = {2025: 23_500, 2026: 24_500}
STD_DEDUCTION = {
    2025: {"single": 15_750, "mfj": 31_500, "hoh": 23_625},
    2026: {"single": 16_100, "mfj": 32_200, "hoh": 24_150},
}
# Upper bounds of the 10/12/22/24/32/35% bands; 37% above.
BRACKETS = {
    2025: {
        "single": [11_925, 48_475, 103_350, 197_300, 250_525, 626_350],
        "mfj": [23_850, 96_950, 206_700, 394_600, 501_050, 751_600],
        "hoh": [17_000, 64_850, 103_350, 197_300, 250_500, 626_350],
    },
    2026: {
        "single": [12_400, 50_400, 105_700, 201_775, 256_225, 640_600],
        "mfj": [24_800, 100_800, 211_400, 403_550, 512_450, 768_700],
        "hoh": [17_700, 67_450, 105_700, 201_750, 256_200, 640_600],
    },
}
RATES = [0.10, 0.12, 0.22, 0.24, 0.32, 0.35, 0.37]

PLACES = {
    "TX": ("Austin", "78701"), "CO": ("Denver", "80202"), "OH": ("Columbus", "43215"),
    "FL": ("Tampa", "33602"), "OR": ("Portland", "97201"),
}

# user, role, status, state, name, job, employer, employer address, 2025 salary, 401k %, sec125, DD cost, HSA
P = lambda **k: k
PERSONAS = [
    P(user="demo2", role="primary", status="single", state="TX", first="Avery", mi="L", last="Alvarez",
      job="Registered Nurse", employer="Lone Star Medical Center", emp_addr=("4100 Medical Pkwy", "Austin, TX 78756"),
      salary=88_000, k401=0.05, sec125=2_400, dd=9_600, hsa=0),
    P(user="demo3", role="primary", status="mfj", state="CO", first="Jordan", mi="T", last="Brennan",
      job="Software Engineer", employer="Summit Analytics Inc", emp_addr=("1700 Lincoln St Ste 900", "Denver, CO 80203"),
      salary=142_000, k401=0.08, sec125=3_600, dd=21_800, hsa=0),
    P(user="demo3", role="spouse", status="mfj", state="CO", first="Morgan", mi="K", last="Brennan",
      job="Elementary School Teacher", employer="Front Range Public Schools", emp_addr=("900 Education Way", "Aurora, CO 80012"),
      salary=61_000, k401=0.0, sec125=1_800, dd=21_800, hsa=0),
    P(user="demo4", role="primary", status="hoh", state="OH", first="Riley", mi="J", last="Chen",
      job="Warehouse Operations Supervisor", employer="Buckeye Freight Systems", emp_addr=("2250 Distribution Dr", "Columbus, OH 43228"),
      salary=58_000, k401=0.04, sec125=2_100, dd=14_200, hsa=0),
    P(user="demo5", role="primary", status="single", state="FL", first="Casey", mi="R", last="Dubois",
      job="Marketing Manager", employer="Bayline Brands LLC", emp_addr=("401 E Jackson St Ste 1200", "Tampa, FL 33602"),
      salary=96_000, k401=0.06, sec125=2_700, dd=8_900, hsa=0),
    P(user="demo6", role="primary", status="mfj", state="OR", first="Morgan", mi="A", last="Eriksen",
      job="Mechanical Engineer", employer="Cascade Turbine Works", emp_addr=("7800 NE Airport Way", "Portland, OR 97218"),
      salary=118_000, k401=0.07, sec125=3_000, dd=20_400, hsa=0),
    P(user="demo6", role="spouse", status="mfj", state="OR", first="Taylor", mi="N", last="Eriksen",
      job="Dental Hygienist", employer="Rose City Dental Group", emp_addr=("1250 SW Broadway", "Portland, OR 97201"),
      salary=84_000, k401=0.03, sec125=0, dd=0, hsa=0),
    P(user="demo7", role="primary", status="hoh", state="TX", first="Quinn", mi="M", last="Fofana",
      job="Restaurant General Manager", employer="Pecan Street Hospitality", emp_addr=("310 E 6th St", "Austin, TX 78701"),
      salary=64_000, k401=0.0, sec125=1_900, dd=11_300, hsa=0),
    P(user="demo8", role="primary", status="single", state="CO", first="Rowan", mi="D", last="Gupta",
      job="Journeyman Electrician", employer="Mile High Electrical Contractors", emp_addr=("5600 Brighton Blvd", "Denver, CO 80216"),
      salary=72_000, k401=0.05, sec125=2_200, dd=10_100, hsa=0),
    P(user="demo9", role="primary", status="mfj", state="OH", first="Harper", mi="S", last="Haddad",
      job="Staff Accountant", employer="Scioto Valley Advisors", emp_addr=("88 E Broad St Ste 400", "Columbus, OH 43215"),
      salary=87_000, k401=0.06, sec125=2_500, dd=19_600, hsa=0),
    P(user="demo9", role="spouse", status="mfj", state="OH", first="Emerson", mi="P", last="Haddad",
      job="Staff Pharmacist", employer="Olentangy Pharmacy Group", emp_addr=("1450 Olentangy River Rd", "Columbus, OH 43212"),
      salary=128_000, k401=0.04, sec125=2_900, dd=19_600, hsa=0),
    P(user="demo10", role="primary", status="hoh", state="OR", first="Dakota", mi="E", last="Ito",
      job="Paramedic", employer="Multnomah Valley EMS", emp_addr=("3030 SE Division St", "Portland, OR 97202"),
      salary=67_000, k401=0.05, sec125=2_000, dd=12_700, hsa=0),
    P(user="demo11", role="primary", status="single", state="FL", first="Sage", mi="B", last="Jensen",
      job="Sales Director (software)", employer="Gulf Coast Logistics Software", emp_addr=("100 N Tampa St Ste 3300", "Tampa, FL 33602"),
      salary=195_000, k401=0.10, sec125=3_200, dd=9_400, hsa=0),
    P(user="demo12", role="primary", status="mfj", state="TX", first="Avery", mi="C", last="Kowalski",
      job="Civil Engineer", employer="Colorado River Engineering PLLC", emp_addr=("600 Congress Ave Ste 1500", "Austin, TX 78701"),
      salary=105_000, k401=0.06, sec125=2_600, dd=21_100, hsa=0),
    P(user="demo12", role="spouse", status="mfj", state="TX", first="Jordan", mi="W", last="Kowalski",
      job="Graphic Designer", employer="Tinyhouse Studio Inc", emp_addr=("2112 E Cesar Chavez St", "Austin, TX 78702"),
      salary=68_000, k401=0.0, sec125=0, dd=0, hsa=0),
]


# One child per non-single household (kept on the primary persona's user id). SSNs start with 9.
DEPENDENTS = {
    "demo3": [("Mia", "2018-04-12")], "demo4": [("Noah", "2015-09-03")], "demo6": [("Leo", "2019-01-22")],
    "demo7": [("Ivy", "2016-06-30")], "demo9": [("Eli", "2017-11-05")], "demo10": [("Ruby", "2014-03-18")],
    "demo12": [("Sam", "2020-08-09")],
}


def household_address(user):
    """The primary filer's address; a spouse shares it."""
    n = next(i for i, q in enumerate(PERSONAS) if q["user"] == user and q["role"] == "primary") + 1
    return f"{100 + n * 7} Demo Street"


def date_of_birth(idx):
    n = idx + 1
    return f"{1970 + (n * 7) % 28}-{1 + (n * 5) % 12:02d}-{1 + (n * 11) % 28:02d}"


def money(v):
    return f"{v:,.2f}"


def r2(v):
    return round(v + 1e-9, 2)


def federal_tax(taxable, bounds):
    tax, lower = 0.0, 0.0
    for upper, rate in zip(bounds + [float("inf")], RATES):
        if taxable > lower:
            tax += (min(taxable, upper) - lower) * rate
        lower = upper
    return tax


def build_w2(idx, p, year):
    gross = round(p["salary"] * (RAISE.get(year, 1.0)), -2)
    k401 = min(round(gross * p["k401"], 2), K401_LIMIT[year])
    sec125 = float(p["sec125"])
    box5 = gross - sec125
    box1 = gross - sec125 - k401 - float(p["hsa"])  # employer HSA via cafeteria plan is excluded from box 1
    box3 = min(box5, SS_WAGE_BASE[year])
    taxable = max(0.0, box1 - STD_DEDUCTION[year][p["status"]])
    jitter = 0.97 + (zlib.crc32(f"{p['user']}{p['role']}{year}".encode()) % 7) / 100  # 0.97..1.03
    fed = r2(federal_tax(taxable, BRACKETS[year][p["status"]]) * jitter)
    ss, med = r2(box3 * 0.062), r2(box5 * 0.0145)

    state_wages = state_tax = local_wages = local_tax = None
    other = []
    st = p["state"]
    if st == "CO":
        state_wages, state_tax = box1, r2(box1 * 0.044)
        other.append(("CO FAMLI", r2(min(box5, SS_WAGE_BASE[year]) * 0.0044)))
    elif st == "OH":
        state_wages, state_tax = box1, r2(max(0.0, box1 - 26_050) * 0.0275)
        local_wages, local_tax = box5, r2(box5 * 0.025)
    elif st == "OR":
        state_wages, state_tax = box1, r2(box1 * 0.065)
        other += [("OR STT", r2(box5 * 0.001)), ("OR PFML", r2(box5 * 0.006))]

    codes = []
    if k401:
        codes.append(("D", k401))
    if p["dd"]:
        codes.append(("DD", float(p["dd"])))
    if p["hsa"]:
        codes.append(("W", float(p["hsa"])))

    n = idx + 1
    return {
        "taxYear": year,
        "employee": {
            "ssn": f"9{n + 70:02d}-{10 + n:02d}-{4000 + n * 113:04d}",
            "firstName": p["first"], "middleInitial": p["mi"], "lastName": p["last"],
            "dateOfBirth": date_of_birth(idx),
            "addressLine1": household_address(p["user"]), "cityStateZip": f"{PLACES[st][0]}, {st} {PLACES[st][1]}",
        },
        "employer": {
            "ein": f"9{n % 10}-{1000000 + n * 70321:07d}"[:10],
            "name": p["employer"], "addressLine1": p["emp_addr"][0], "cityStateZip": p["emp_addr"][1],
            "controlNumber": f"{year % 100}-{n:04d}-{p['role'][0].upper()}",
            "stateId": f"{st} {2000000 + n * 4157:07d}",
        },
        "boxes": {
            "1": r2(box1), "2": fed, "3": r2(box3), "4": ss, "5": r2(box5), "6": med,
            "7": None, "8": None, "10": None, "11": None,
            "12": [{"code": c, "amount": r2(a)} for c, a in codes],
            "13": {"statutoryEmployee": False, "retirementPlan": k401 > 0, "thirdPartySickPay": False},
            "14": [{"label": l, "amount": a} for l, a in other],
            "15": {"state": st, "employerStateId": f"{st} {2000000 + n * 4157:07d}"} if state_tax is not None else None,
            "16": r2(state_wages) if state_wages is not None else None,
            "17": state_tax,
            "18": r2(local_wages) if local_wages is not None else None,
            "19": local_tax,
            "20": "COLUMBUS" if local_tax is not None else None,
        },
    }


# ---------------------------------------------------------------- drawing
L, W = 36, 540
FONT, MONO = "Helvetica", "Courier"


def cell(c, x, y, w, h, label, lines=(), align="left", size=9):
    """A form box with its small label top-left and mono value text. y is the top edge."""
    c.setLineWidth(0.6)
    c.rect(x, y - h, w, h)
    c.setFont(FONT, 5.6)
    c.drawString(x + 3, y - 7, label)
    c.setFont(MONO, size)
    for i, text in enumerate(lines):
        ty = y - 17 - i * (size + 1.5)
        if align == "right":
            c.drawRightString(x + w - 5, ty, text)
        else:
            c.drawString(x + 5, ty, text)


def draw_copy(c, w2, copy_title, copy_note):
    e, er, b = w2["employee"], w2["employer"], w2["boxes"]
    year = w2["taxYear"]
    top = 704

    c.setFont("Helvetica-Bold", 7)
    c.setFillColorRGB(0.6, 0.1, 0.1)
    c.drawCentredString(306, 772, "MOCK DATA FOR TESTING — fictional person, employer and SSN. Not an official tax document.")
    c.setFillColorRGB(0, 0, 0)

    # a / OMB
    cell(c, L, top, 270, 26, "a  Employee's social security number", [e["ssn"]])
    cell(c, L + 270, top, 270, 26, "OMB No. 1545-0008", [])
    y = top - 26
    # b | 1 | 2
    cell(c, L, y, 270, 30, "b  Employer identification number (EIN)", [er["ein"]])
    cell(c, L + 270, y, 135, 30, "1  Wages, tips, other compensation", [money(b["1"])], "right")
    cell(c, L + 405, y, 135, 30, "2  Federal income tax withheld", [money(b["2"])], "right")
    y -= 30
    # c | rows 3-8
    cell(c, L, y, 270, 78, "c  Employer's name, address, and ZIP code",
         [er["name"], er["addressLine1"], er["cityStateZip"]])
    cell(c, L + 270, y, 135, 26, "3  Social security wages", [money(b["3"])], "right")
    cell(c, L + 405, y, 135, 26, "4  Social security tax withheld", [money(b["4"])], "right")
    cell(c, L + 270, y - 26, 135, 26, "5  Medicare wages and tips", [money(b["5"])], "right")
    cell(c, L + 405, y - 26, 135, 26, "6  Medicare tax withheld", [money(b["6"])], "right")
    cell(c, L + 270, y - 52, 135, 26, "7  Social security tips", [], "right")
    cell(c, L + 405, y - 52, 135, 26, "8  Allocated tips", [], "right")
    y -= 78
    # d | 9 | 10
    cell(c, L, y, 270, 26, "d  Control number", [er["controlNumber"]])
    cell(c, L + 270, y, 135, 26, "9", [], "right")
    cell(c, L + 405, y, 135, 26, "10  Dependent care benefits", [], "right")
    y -= 26
    # e (52) | 11,12a | 13,12b
    cell(c, L, y, 270, 52, "e  Employee's first name and initial      Last name",
         [f"{e['firstName']} {e['middleInitial']}    {e['lastName']}"])
    codes = b["12"] + [None] * 4
    def code_lines(i):
        entry = codes[i]
        return [f"{entry['code']:<3}{money(entry['amount']):>14}"] if entry else []
    cell(c, L + 270, y, 135, 26, "11  Nonqualified plans", [], "right")
    cell(c, L + 405, y, 135, 26, "12a  See instructions for box 12", code_lines(0))
    y2 = y - 26
    cell(c, L + 270, y2, 135, 26, "13", [])
    c.setFont(FONT, 5.2)
    for i, (text, on) in enumerate([("Statutory employee", b["13"]["statutoryEmployee"]),
                                    ("Retirement plan", b["13"]["retirementPlan"]),
                                    ("Third-party sick pay", b["13"]["thirdPartySickPay"])]):
        bx = L + 275 + i * 44
        c.rect(bx, y2 - 20, 6, 6)
        if on:
            c.setFont(MONO, 8)
            c.drawString(bx + 0.5, y2 - 19.5, "X")
            c.setFont(FONT, 5.2)
        c.drawString(bx + 8, y2 - 19, text.split()[0] if i != 1 else "Retirement")
    cell(c, L + 405, y2, 135, 26, "12b", code_lines(1))
    y -= 52
    # f address row replaced: 14 | 12c / 12d
    other_lines = [f"{o['label']} {money(o['amount'])}" for o in b["14"]]
    cell(c, L, y, 270, 52, "f  Employee's address and ZIP code", [e["addressLine1"], e["cityStateZip"]])
    cell(c, L + 270, y, 135, 52, "14  Other", other_lines, size=7.5)
    cell(c, L + 405, y, 135, 26, "12c", code_lines(2))
    cell(c, L + 405, y - 26, 135, 26, "12d", code_lines(3))
    y -= 52
    # 15-20
    st = b["15"]
    cw = [120, 100, 90, 90, 80, 60]
    xs = [L]
    for width in cw[:-1]:
        xs.append(xs[-1] + width)
    cell(c, xs[0], y, cw[0], 40, "15  State   Employer's state ID number",
         [f"{st['state']}  {st['employerStateId'].split(' ')[1]}"] if st else [], size=8)
    cell(c, xs[1], y, cw[1], 40, "16  State wages, tips, etc.", [money(b["16"])] if b["16"] is not None else [], "right", 8)
    cell(c, xs[2], y, cw[2], 40, "17  State income tax", [money(b["17"])] if b["17"] is not None else [], "right", 8)
    cell(c, xs[3], y, cw[3], 40, "18  Local wages, tips, etc.", [money(b["18"])] if b["18"] is not None else [], "right", 8)
    cell(c, xs[4], y, cw[4], 40, "19  Local income tax", [money(b["19"])] if b["19"] is not None else [], "right", 8)
    cell(c, xs[5], y, cw[5], 40, "20  Locality name", [b["20"][:8]] if b["20"] else [], size=7)
    y -= 40

    # titles
    ty = 752
    c.setFont("Helvetica-Bold", 22)
    c.drawString(L, ty - 14, "W-2")
    c.setFont("Helvetica-Bold", 12)
    c.drawString(L + 70, ty - 6, "Wage and Tax Statement")
    c.setFont(FONT, 8)
    c.drawString(L + 70, ty - 18, "Department of the Treasury—Internal Revenue Service")
    c.setFont("Helvetica-Bold", 22)
    c.drawRightString(L + W, ty - 14, str(year))
    c.setFont("Helvetica-Bold", 9)
    c.drawString(L, y - 30, copy_title)
    c.setFont(FONT, 8)
    c.drawString(L, y - 42, copy_note)
    c.setFont(FONT, 7)
    c.drawString(L, y - 68, f"Form W-2 ({year}) — employee copy. Keep for your records. This is a sample document generated for software testing;")
    c.drawString(L, y - 77, "the person, employer, EIN and SSN do not exist.")


def main():
    for y in YEARS:
        (HERE / str(y)).mkdir(exist_ok=True)
    manifest = []
    for idx, p in enumerate(PERSONAS):
        for year in YEARS:
            w2 = build_w2(idx, p, year)
            rel = f"{year}/{p['user']}-{p['role']}-{p['last'].lower()}-W2-{year}.pdf"
            c = canvas.Canvas(str(HERE / rel), pagesize=letter)
            c.setTitle(f"Form W-2 {year} (MOCK) - {p['first']} {p['last']}")
            c.setAuthor(p["employer"])
            draw_copy(c, w2, "Copy B—To Be Filed With Employee's FEDERAL Tax Return.",
                      "This information is being furnished to the Internal Revenue Service.")
            c.showPage()
            draw_copy(c, w2, "Copy 2—To Be Filed With Employee's State, City, or Local Income Tax Return.", "")
            c.showPage()
            c.save()
            manifest.append({"file": rel, "user": f"{p['user']}@example.com", "role": p["role"],
                             "filingStatus": p["status"], "profession": p["job"], **w2})
    (HERE / "manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    personas = []
    for idx, p in enumerate(PERSONAS):
        e = build_w2(idx, p, YEARS[0])["employee"]
        city, postal = PLACES[p["state"]]
        entry = {
            "email": f"{p['user']}@example.com", "role": p["role"], "filingStatus": p["status"],
            "profession": p["job"], "salary2025": p["salary"],
            "firstName": e["firstName"], "middleInitial": e["middleInitial"], "lastName": e["lastName"],
            "dateOfBirth": e["dateOfBirth"], "ssn": e["ssn"].replace("-", ""),
            "addressLine1": e["addressLine1"], "city": city, "state": p["state"], "postalCode": postal,
            "employerName": p["employer"],
            "dependents": [],
        }
        if p["role"] == "primary":
            entry["dependents"] = [
                {"firstName": f, "lastName": p["last"], "dateOfBirth": d, "ssn": f"9{80 + k + idx:02d}{10 + idx:02d}{5000 + idx * 31 + k:04d}"}
                for k, (f, d) in enumerate(DEPENDENTS.get(p["user"], []))]
        personas.append(entry)
    (HERE / "personas.json").write_text(json.dumps(personas, indent=2), encoding="utf-8")
    print(f"wrote {len(manifest)} PDFs")


if __name__ == "__main__":
    main()
