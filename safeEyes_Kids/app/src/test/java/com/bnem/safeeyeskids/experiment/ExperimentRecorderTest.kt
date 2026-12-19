package com.bnem.safeeyeskids.experiment

import com.bnem.safeeyeskids.distance.DistanceMethod
import com.bnem.safeeyeskids.distance.DistanceReading
import com.bnem.safeeyeskids.distance.DistanceSnapshot
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test
import java.time.LocalDateTime

class ExperimentRecorderTest {

    private fun snapshot(t: Long, cm: Float?, iris: Float? = cm) = DistanceSnapshot(
        timestampMs = t,
        faceFound = cm != null,
        faceCount = if (cm != null) 1 else 0,
        yawDegrees = if (cm != null) 2f else null,
        eyeDistancePx = cm?.let { 2700f / it },
        irisDiameterPx = null,
        focalLengthPx = 420f,
        readings = mapOf(
            DistanceMethod.FACE_EYES_AGE to DistanceReading(cm, DistanceMethod.FACE_EYES_AGE, 1f, t),
            DistanceMethod.IRIS to DistanceReading(iris, DistanceMethod.IRIS, 1f, t),
            DistanceMethod.FACE_EYES_AUTO to DistanceReading(null, DistanceMethod.FACE_EYES_AUTO, 1f, t),
            DistanceMethod.FACE_EYES_CALIBRATED to DistanceReading(cm, DistanceMethod.FACE_EYES_CALIBRATED, 1f, t),
        ),
        primary = null,
    )

    /** Gửi snapshot mỗi 200 ms (5 khung/giây) từ startMs đến endMs, trả kết quả cuối cùng. */
    private fun feed(r: ExperimentRecorder, startMs: Long, endMs: Long, cmAt: (Long) -> Float?): ExperimentResult? {
        var result: ExperimentResult? = null
        var t = startMs
        while (t <= endMs && result == null) {
            result = r.onSnapshot(snapshot(t, cmAt(t)))
            t += 200
        }
        return result
    }

    @Test
    fun notStarted_ignoresSnapshots() {
        val r = ExperimentRecorder()
        assertNull(r.onSnapshot(snapshot(0, 30f)))
        assertFalse(r.isRecording)
    }

    @Test
    fun averagesOnlyAfterSettleTime() {
        val r = ExperimentRecorder(settleMs = 1_000, collectMs = 3_000)
        r.start(trueDistanceCm = 30, condition = "sáng", ageYears = 20)
        // Giây đầu (đang ổn định) báo 50 cm – phải bị bỏ qua; sau đó ổn định 30 cm.
        val result = feed(r, 10_000, 20_000) { t -> if (t < 11_000) 50f else 30f }

        assertTrue(result is ExperimentResult.Success)
        val row = (result as ExperimentResult.Success).row
        assertEquals(30, row.trueDistanceCm)
        assertEquals(30f, row.methodCm[DistanceMethod.FACE_EYES_AGE]!!, 0.01f)
        assertEquals(30f, row.methodCm[DistanceMethod.IRIS]!!, 0.01f)
        assertNull(row.methodCm[DistanceMethod.FACE_EYES_AUTO]) // phương pháp chưa có số → ô trống
        assertFalse(r.isRecording)
    }

    @Test
    fun averagesNoisyValues() {
        val r = ExperimentRecorder(settleMs = 0, collectMs = 2_000)
        r.start(40, "", 20)
        var i = 0
        val result = feed(r, 0, 10_000) { (if (i++ % 2 == 0) 38f else 42f) }
        val row = (result as ExperimentResult.Success).row
        assertEquals(40f, row.methodCm[DistanceMethod.FACE_EYES_AGE]!!, 0.5f)
    }

    @Test
    fun noFace_fails() {
        val r = ExperimentRecorder()
        r.start(30, "", 20)
        val result = feed(r, 0, 10_000) { null }
        assertTrue(result is ExperimentResult.Failed)
        assertFalse(r.isRecording)
    }

    @Test
    fun csvLine_usesDotDecimal_andQuotesCondition() {
        val row = ExperimentRow(
            trueDistanceCm = 25,
            condition = "tối, đeo kính",
            ageYears = 20,
            sampleCount = 15,
            methodCm = mapOf(DistanceMethod.FACE_EYES_AGE to 24.567f, DistanceMethod.IRIS to null),
            eyeDistancePx = 100f, irisDiameterPx = null, yawDegrees = -3f, focalLengthPx = 420f,
            faceCount = 2,
        )
        val line = ExperimentCsvFormat.toLine(7, LocalDateTime.of(2026, 12, 19, 14, 30, 5), row)

        assertEquals(
            "7,2026-12-19T14:30:05,\"tối, đeo kính\",20,25,15,24.57,,,,100.00,,-3.00,420.00,2",
            line,
        )
        assertEquals(15, ExperimentCsvFormat.HEADER.split(",").size)
        assertEquals("tối, đeo kính" to 25, ExperimentCsvFormat.parseKey(line))
    }
}
