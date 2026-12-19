package com.bnem.safeeyeskids.distance

/**
 * Trung bình trượt theo THỜI GIAN (không theo số mẫu): giữ các mẫu trong windowMs gần nhất.
 * Lý do: số khung hình/giây thay đổi theo máy, còn "làm mượt ~1 giây" (CLAUDE.md mục 6)
 * là yêu cầu theo thời gian.
 */
class MovingAverage(private val windowMs: Long) {

    private val samples = ArrayDeque<Pair<Long, Float>>()

    /** Thêm một mẫu, bỏ các mẫu cũ hơn cửa sổ, trả về giá trị trung bình hiện tại. */
    fun add(value: Float, timestampMs: Long): Float {
        samples.addLast(timestampMs to value)
        while (samples.first().first < timestampMs - windowMs) {
            samples.removeFirst()
        }
        return samples.map { it.second }.average().toFloat()
    }

    fun average(): Float? =
        if (samples.isEmpty()) null else samples.map { it.second }.average().toFloat()

    fun reset() = samples.clear()
}
