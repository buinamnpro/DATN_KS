package com.bnem.safeeyeskids.experiment

import com.bnem.safeeyeskids.distance.DistanceMethod
import com.bnem.safeeyeskids.distance.DistanceSnapshot

/** Kết quả của MỘT lượt đo thực nghiệm: khoảng cách thật (thước) + trung bình của từng phương pháp. */
data class ExperimentRow(
    val trueDistanceCm: Int,
    val condition: String,
    val ageYears: Int,
    val sampleCount: Int,
    /** Trung bình từng phương pháp trong lượt đo; null nếu phương pháp đó không đủ mẫu. */
    val methodCm: Map<DistanceMethod, Float?>,
    val eyeDistancePx: Float?,
    val irisDiameterPx: Float?,
    val yawDegrees: Float?,
    val focalLengthPx: Float?,
    /** Số khuôn mặt nhiều nhất thấy trong lượt đo (≥ 2 = có người khác trong khung hình). */
    val faceCount: Int = 1,
)

sealed interface ExperimentResult {
    data class Success(val row: ExperimentRow) : ExperimentResult
    data class Failed(val reason: String) : ExperimentResult
}

/**
 * Ghi MỘT lượt đo: sau khi bấm nút mốc (vd. 30 cm), bỏ qua [settleMs] đầu (tay vừa chạm
 * điện thoại, máy còn rung) rồi gom các snapshot trong [collectMs] và lấy trung bình.
 *
 * Vì sao lấy trung bình vài giây? Một khung hình đơn lẻ có thể nhiễu; trung bình nhiều
 * khung hình cho con số đại diện cho cả lượt, giống cách người đo đọc thước khi đã ổn định.
 *
 * Không phụ thuộc Android → viết unit test được. Thời gian lấy từ chính snapshot,
 * nên không bị lệch đồng hồ giữa luồng camera và giao diện.
 */
class ExperimentRecorder(
    private val settleMs: Long = 1_000L,
    private val collectMs: Long = 3_000L,
    private val minSamples: Int = 5,
) {
    private var pending: Pending? = null

    private class Pending(val trueDistanceCm: Int, val condition: String, val ageYears: Int) {
        var startMs: Long? = null
        val snapshots = mutableListOf<DistanceSnapshot>()
    }

    val isRecording: Boolean get() = pending != null

    fun start(trueDistanceCm: Int, condition: String, ageYears: Int) {
        pending = Pending(trueDistanceCm, condition.trim(), ageYears)
    }

    fun cancel() {
        pending = null
    }

    /** Tiến độ 0..1 của lượt đang ghi (để vẽ thanh tiến độ), null nếu không ghi. */
    fun progress(nowMs: Long): Float? {
        val p = pending ?: return null
        val start = p.startMs ?: return 0f
        return ((nowMs - start).toFloat() / (settleMs + collectMs)).coerceIn(0f, 1f)
    }

    /** Đưa snapshot mới vào; trả về kết quả khi lượt đo kết thúc, ngược lại trả null. */
    fun onSnapshot(snapshot: DistanceSnapshot): ExperimentResult? {
        val p = pending ?: return null
        val start = p.startMs ?: snapshot.timestampMs.also { p.startMs = it }
        val elapsed = snapshot.timestampMs - start

        if (elapsed >= settleMs && snapshot.faceFound) p.snapshots += snapshot
        if (elapsed < settleMs + collectMs) return null

        pending = null
        val samples = p.snapshots
        if (samples.size < minSamples) {
            return ExperimentResult.Failed("Không thấy khuôn mặt đủ lâu (${samples.size} mẫu). Đo lại nhé.")
        }
        val methodCm = DistanceMethod.entries.associateWith { method ->
            meanOrNull(samples.map { it.readings[method]?.distanceCm })
        }
        return ExperimentResult.Success(
            ExperimentRow(
                trueDistanceCm = p.trueDistanceCm,
                condition = p.condition,
                ageYears = p.ageYears,
                sampleCount = samples.size,
                methodCm = methodCm,
                eyeDistancePx = meanOrNull(samples.map { it.eyeDistancePx }),
                irisDiameterPx = meanOrNull(samples.map { it.irisDiameterPx }),
                yawDegrees = meanOrNull(samples.map { it.yawDegrees }),
                focalLengthPx = meanOrNull(samples.map { it.focalLengthPx }),
                faceCount = samples.maxOf { it.faceCount },
            ),
        )
    }

    /** Trung bình các giá trị khác null; null nếu không đủ [minSamples] giá trị. */
    private fun meanOrNull(values: List<Float?>): Float? {
        val valid = values.filterNotNull()
        return if (valid.size >= minSamples) valid.average().toFloat() else null
    }
}
