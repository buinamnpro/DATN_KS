package com.bnem.safeeyeskids.experiment

import android.content.Context
import com.bnem.safeeyeskids.distance.DistanceMethod
import java.io.File
import java.time.LocalDateTime
import java.time.format.DateTimeFormatter
import java.util.Locale

/**
 * Định dạng CSV của thực nghiệm. Tách khỏi phần đọc/ghi file để viết unit test được.
 *
 * Lưu ý: số luôn viết bằng dấu CHẤM (Locale.US). Nếu dùng locale tiếng Việt, 30,5 sẽ
 * thành "30,5" và làm vỡ cột CSV.
 */
object ExperimentCsvFormat {
    /** Thứ tự cột của các phương pháp – script Python đọc theo tên cột này. */
    val METHOD_COLUMNS = linkedMapOf(
        DistanceMethod.FACE_EYES_AGE to "a_age_cm",
        DistanceMethod.IRIS to "b_iris_cm",
        DistanceMethod.FACE_EYES_AUTO to "a_auto_cm",
        DistanceMethod.FACE_EYES_CALIBRATED to "a_manual_cm",
    )

    val HEADER: String = (
        listOf("trial", "time", "condition", "age_years", "true_cm", "samples") +
            METHOD_COLUMNS.values +
            listOf("eye_px", "iris_px", "yaw_deg", "focal_px", "faces")
        ).joinToString(",")

    fun toLine(trial: Int, time: LocalDateTime, row: ExperimentRow): String = (
        listOf(
            trial.toString(),
            time.format(DateTimeFormatter.ISO_LOCAL_DATE_TIME.withLocale(Locale.US)).take(19),
            quote(row.condition),
            row.ageYears.toString(),
            row.trueDistanceCm.toString(),
            row.sampleCount.toString(),
        ) +
            METHOD_COLUMNS.keys.map { num(row.methodCm[it]) } +
            listOf(
                num(row.eyeDistancePx), num(row.irisDiameterPx), num(row.yawDegrees), num(row.focalLengthPx),
                row.faceCount.toString(),
            )
        ).joinToString(",")

    /** Số với 2 chữ số thập phân, ô trống nếu không đo được. */
    private fun num(v: Float?): String = v?.let { String.format(Locale.US, "%.2f", it) } ?: ""

    /** Bọc ngoặc kép nếu ghi chú có dấu phẩy / ngoặc kép (chuẩn CSV RFC 4180). */
    fun quote(text: String): String =
        if (text.any { it == ',' || it == '"' || it == '\n' }) "\"" + text.replace("\"", "\"\"") + "\"" else text

    /** Lấy (điều kiện, khoảng cách thật) từ một dòng – dùng để đếm số lượt đã đo. */
    fun parseKey(line: String): Pair<String, Int>? {
        val cells = splitCsv(line)
        val trueCm = cells.getOrNull(4)?.toIntOrNull() ?: return null
        return (cells.getOrNull(2) ?: "") to trueCm
    }

    private fun splitCsv(line: String): List<String> {
        val cells = mutableListOf<String>()
        val sb = StringBuilder()
        var inQuotes = false
        var i = 0
        while (i < line.length) {
            val c = line[i]
            when {
                inQuotes && c == '"' && line.getOrNull(i + 1) == '"' -> { sb.append('"'); i++ }
                c == '"' -> inQuotes = !inQuotes
                c == ',' && !inQuotes -> { cells += sb.toString(); sb.clear() }
                else -> sb.append(c)
            }
            i++
        }
        cells += sb.toString()
        return cells
    }
}

/**
 * Đọc/ghi file CSV trong thư mục riêng của app:
 * /sdcard/Android/data/com.bnem.safeeyeskids/files/experiments/distance_experiment.csv
 * Không cần xin quyền bộ nhớ; lấy về máy tính bằng `adb pull`. File chỉ chứa SỐ, không chứa ảnh.
 */
class ExperimentCsvFile(context: Context) {
    val file: File = File(context.getExternalFilesDir(null), "experiments/distance_experiment.csv")

    private fun dataLines(): List<String> =
        if (file.exists()) file.readLines().drop(1).filter { it.isNotBlank() } else emptyList()

    /** Ghi thêm một dòng, trả về số thứ tự lượt đo. */
    fun append(row: ExperimentRow, time: LocalDateTime = LocalDateTime.now()): Int {
        file.parentFile?.mkdirs()
        archiveIfOldFormat()
        if (!file.exists() || file.length() == 0L) file.writeText(ExperimentCsvFormat.HEADER + "\n")
        val trial = (dataLines().lastOrNull()?.substringBefore(',')?.toIntOrNull() ?: 0) + 1
        file.appendText(ExperimentCsvFormat.toLine(trial, time, row) + "\n")
        return trial
    }

    /**
     * File ghi bằng phiên bản cũ (khác cột) thì đổi tên thành distance_experiment_old_<thời gian>.csv
     * rồi bắt đầu file mới, để không trộn 2 định dạng cột trong một file.
     */
    private fun archiveIfOldFormat() {
        if (!file.exists()) return
        val header = file.bufferedReader().use { it.readLine() }
        if (header != null && header != ExperimentCsvFormat.HEADER) {
            file.renameTo(File(file.parentFile, "distance_experiment_old_${System.currentTimeMillis()}.csv"))
        }
    }

    /** Xóa lượt đo cuối (khi lỡ đo sai: chưa ngồi đúng mốc, quay đầu…). */
    fun removeLast(): Boolean {
        val lines = dataLines()
        if (lines.isEmpty()) return false
        file.writeText((listOf(ExperimentCsvFormat.HEADER) + lines.dropLast(1)).joinToString("\n", postfix = "\n"))
        return true
    }

    /** Đếm số lượt đã đo theo (điều kiện, khoảng cách thật). */
    fun counts(): Map<Pair<String, Int>, Int> =
        dataLines().mapNotNull { ExperimentCsvFormat.parseKey(it) }.groupingBy { it }.eachCount()

    fun totalCount(): Int = dataLines().size
}
