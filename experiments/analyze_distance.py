#!/usr/bin/env python3
"""
Phân tích thực nghiệm đo khoảng cách (CLAUDE.md mục 6).

Đầu vào: file CSV do app ghi (màn "Thực nghiệm"), lấy về bằng:
    adb pull /sdcard/Android/data/com.bnem.safeeyeskids/files/experiments/distance_experiment.csv experiments/data/

Chạy:
    python3 experiments/analyze_distance.py experiments/data/distance_experiment.csv [--threshold 30]

Tính cho từng phương pháp:
  - MAE  (sai số tuyệt đối trung bình, cm): |đo - thật| trung bình. Càng nhỏ càng tốt.
  - Bias (sai lệch trung bình, cm): đo - thật trung bình. Âm = báo GẦN hơn thực tế (nhắc sớm, an toàn);
         dương = báo XA hơn (có thể bỏ sót).
  - Tỉ lệ quyết định đúng: app nói "quá gần" (đo < ngưỡng) có khớp với thước (thật < ngưỡng) không.
    Bỏ qua các lượt đo đúng bằng ngưỡng vì ở đó "gần/không gần" là ranh giới, không có đáp án rõ.

Chỉ dùng thư viện chuẩn của Python, không cần cài thêm gì.
"""
import argparse
import csv
import statistics
import sys
from collections import defaultdict

METHODS = [
    ("a_age_cm", "A · theo tuổi"),
    ("b_iris_cm", "B · mống mắt"),
    ("a_auto_cm", "A · tự hiệu chuẩn bằng B"),
    ("a_manual_cm", "A · hiệu chuẩn tay"),
]


def load_rows(paths):
    rows = []
    for path in paths:
        with open(path, newline="", encoding="utf-8") as f:
            for r in csv.DictReader(f):
                r["true_cm"] = float(r["true_cm"])
                # Cột "faces" có từ phiên bản app sau (chọn mặt gần nhất); file cũ không có → để trống.
                r["faces"] = int(r["faces"]) if r.get("faces") else None
                for col, _ in METHODS:
                    r[col] = float(r[col]) if r.get(col) else None
                rows.append(r)
    return rows


def stats(pairs, threshold):
    """pairs: danh sách (thật, đo). Trả về dict các chỉ số."""
    if not pairs:
        return None
    errors = [m - t for t, m in pairs]
    decided = [(t, m) for t, m in pairs if t != threshold]
    correct = sum((t < threshold) == (m < threshold) for t, m in decided)
    # Bỏ sót = thật đang quá gần nhưng app nói không gần (lỗi nguy hiểm hơn).
    missed = sum(t < threshold <= m for t, m in decided)
    false_alarm = sum(m < threshold <= t for t, m in decided)
    return {
        "n": len(pairs),
        "mae": statistics.mean(abs(e) for e in errors),
        "bias": statistics.mean(errors),
        "max": max(abs(e) for e in errors),
        "acc": (correct / len(decided)) if decided else None,
        "missed": missed,
        "false_alarm": false_alarm,
        "n_decided": len(decided),
    }


def fmt(v, pct=False):
    if v is None:
        return "—"
    return f"{v * 100:.0f}%" if pct else f"{v:.2f}"


def print_table(title, header, lines):
    print(f"\n### {title}\n")
    print("| " + " | ".join(header) + " |")
    print("|" + "---|" * len(header))
    for line in lines:
        print("| " + " | ".join(line) + " |")


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("csv", nargs="+", help="file CSV từ app (có thể nhiều file)")
    ap.add_argument("--threshold", type=float, default=30.0, help="ngưỡng 'quá gần' (cm), mặc định 30")
    args = ap.parse_args()

    rows = load_rows(args.csv)
    if not rows:
        sys.exit("Không có dòng dữ liệu nào.")
    th = args.threshold
    conditions = sorted({r["condition"] or "(trống)" for r in rows})
    distances = sorted({r["true_cm"] for r in rows})

    print(f"# Kết quả thực nghiệm đo khoảng cách\n")
    print(f"- Số lượt đo: **{len(rows)}**, ngưỡng 'quá gần': **{th:g} cm**")
    print(f"- Mốc khoảng cách: {', '.join(f'{d:g}' for d in distances)} cm")
    print(f"- Điều kiện: {' / '.join(conditions)}")

    # 1. Tổng hợp theo phương pháp
    lines = []
    for col, label in METHODS:
        s = stats([(r["true_cm"], r[col]) for r in rows if r[col] is not None], th)
        if s is None:
            lines.append([label, "0", "—", "—", "—", "—", "—", "—"])
            continue
        lines.append([
            label, str(s["n"]), fmt(s["mae"]), fmt(s["bias"]), fmt(s["max"]),
            fmt(s["acc"], pct=True), str(s["missed"]), str(s["false_alarm"]),
        ])
    print_table(
        "1. Tổng hợp theo phương pháp",
        ["Phương pháp", "Số lượt", "MAE (cm)", "Bias (cm)", "Sai lớn nhất (cm)",
         "Quyết định đúng", "Bỏ sót", "Báo nhầm"],
        lines,
    )
    print(f"\n_Quyết định đúng/Bỏ sót/Báo nhầm không tính các lượt đo đúng {th:g} cm._")

    # 2. MAE theo từng mốc
    lines = []
    for d in distances:
        line = [f"{d:g}"]
        for col, _ in METHODS:
            s = stats([(r["true_cm"], r[col]) for r in rows if r["true_cm"] == d and r[col] is not None], th)
            line.append(f"{fmt(s['mae'])} ({fmt(s['bias'])})" if s else "—")
        lines.append(line)
    print_table("2. MAE (bias) theo mốc khoảng cách, cm", ["Thật (cm)"] + [l for _, l in METHODS], lines)

    # 3. MAE theo điều kiện
    if len(conditions) > 1:
        lines = []
        for c in conditions:
            line = [c]
            for col, _ in METHODS:
                s = stats([(r["true_cm"], r[col]) for r in rows
                           if (r["condition"] or "(trống)") == c and r[col] is not None], th)
                line.append(fmt(s["mae"]) if s else "—")
            lines.append(line)
        print_table("3. MAE theo điều kiện, cm", ["Điều kiện"] + [l for _, l in METHODS], lines)

    # 4. Theo số khuôn mặt trong khung hình (1 người / có người khác)
    if any(r["faces"] is not None for r in rows):
        lines = []
        for label, keep in [("1 người", lambda f: f == 1), ("≥ 2 người", lambda f: f >= 2)]:
            sub = [r for r in rows if r["faces"] is not None and keep(r["faces"])]
            if not sub:
                continue
            line = [f"{label} ({len(sub)} lượt)"]
            for col, _ in METHODS:
                s = stats([(r["true_cm"], r[col]) for r in sub if r[col] is not None], th)
                line.append(f"{fmt(s['mae'])} · đúng {fmt(s['acc'], pct=True)}" if s else "—")
            lines.append(line)
        print_table("4. MAE · tỉ lệ quyết định đúng theo số khuôn mặt", ["Khung hình"] + [l for _, l in METHODS], lines)


if __name__ == "__main__":
    main()
