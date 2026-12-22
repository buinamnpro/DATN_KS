package com.bnem.safeeyeskids.distance

/**
 * Quy tắc "ngồi quá gần" (CLAUDE.md mục 6, 00-tong-quan Q7):
 *   - Gần hơn ngưỡng LIÊN TỤC ≥ [alertAfterMs] (3 giây)   → bật cảnh báo (dừng video + giọng nói).
 *   - Đang cảnh báo, xa ≥ ngưỡng LIÊN TỤC ≥ [clearAfterMs] (1 giây) → hết cảnh báo (phát tiếp).
 *
 * Vì sao phải "liên tục"? Trẻ chồm lại gần 1 giây rồi lùi ra là chuyện bình thường;
 * nếu dừng video ngay sẽ báo nhầm liên tục và rất khó chịu. Tương tự khi lùi ra, chờ 1 giây
 * để chắc trẻ đã ngồi yên chỗ xa, tránh video phát/dừng giật cục quanh ngưỡng.
 *
 * Không thấy mặt (distance = null):
 *   - Đang đếm 3 giây → hủy đếm (không đủ bằng chứng là trẻ ngồi gần).
 *   - Đang cảnh báo  → GIỮ cảnh báo, chỉ hết khi thấy lại trẻ ngồi đủ xa.
 *
 * Không phụ thuộc Android → viết unit test được.
 */
class TooCloseDetector(
    var thresholdCm: Float = DEFAULT_THRESHOLD_CM,
    private val alertAfterMs: Long = 3_000L,
    private val clearAfterMs: Long = 1_000L,
) {
    var isAlerting: Boolean = false
        private set

    /** Thời điểm bắt đầu chuỗi "gần" (khi chưa cảnh báo) hoặc chuỗi "xa" (khi đang cảnh báo). */
    private var streakStartMs: Long? = null

    enum class Event { ALERT_STARTED, ALERT_CLEARED }

    /** Đưa một số đo mới vào; trả về sự kiện nếu trạng thái thay đổi, ngược lại null. */
    fun onReading(distanceCm: Float?, timestampMs: Long): Event? {
        if (distanceCm == null) {
            // Mất mặt: ngắt chuỗi đang đếm (gần hoặc xa); trạng thái cảnh báo giữ nguyên.
            streakStartMs = null
            return null
        }
        val tooClose = distanceCm < thresholdCm
        // Chưa cảnh báo: theo dõi chuỗi "gần". Đang cảnh báo: theo dõi chuỗi "xa".
        val inStreak = if (isAlerting) !tooClose else tooClose
        if (!inStreak) {
            streakStartMs = null
            return null
        }
        val start = streakStartMs ?: timestampMs.also { streakStartMs = it }
        val elapsed = timestampMs - start
        return when {
            !isAlerting && elapsed >= alertAfterMs -> {
                isAlerting = true
                streakStartMs = null
                Event.ALERT_STARTED
            }
            isAlerting && elapsed >= clearAfterMs -> {
                isAlerting = false
                streakStartMs = null
                Event.ALERT_CLEARED
            }
            else -> null
        }
    }

    /** Thời gian (ms) đã ngồi gần liên tục, để hiển thị đếm ngược; 0 nếu không đếm. */
    fun closeStreakMs(nowMs: Long): Long =
        if (!isAlerting) streakStartMs?.let { nowMs - it } ?: 0L else 0L

    fun reset() {
        isAlerting = false
        streakStartMs = null
    }

    companion object {
        const val DEFAULT_THRESHOLD_CM = 30f
    }
}
