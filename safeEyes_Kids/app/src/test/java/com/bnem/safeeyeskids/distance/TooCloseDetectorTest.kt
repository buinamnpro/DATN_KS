package com.bnem.safeeyeskids.distance

import com.bnem.safeeyeskids.distance.TooCloseDetector.Event
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class TooCloseDetectorTest {

    /** Gửi cùng một khoảng cách mỗi 200 ms (5 khung/giây) trong khoảng [from, to]; trả về các sự kiện. */
    private fun TooCloseDetector.feed(cm: Float?, from: Long, to: Long): List<Pair<Long, Event>> {
        val events = mutableListOf<Pair<Long, Event>>()
        var t = from
        while (t <= to) {
            onReading(cm, t)?.let { events += t to it }
            t += 200
        }
        return events
    }

    @Test
    fun closeFor3Seconds_alerts_exactlyAt3s() {
        val d = TooCloseDetector()
        val events = d.feed(25f, 0, 5_000)
        assertEquals(listOf(3_000L to Event.ALERT_STARTED), events)
        assertTrue(d.isAlerting)
    }

    @Test
    fun closeOnly2Seconds_thenBack_noAlert() {
        val d = TooCloseDetector()
        val events = d.feed(25f, 0, 2_000) + d.feed(40f, 2_200, 6_000)
        assertTrue(events.isEmpty())
        assertFalse(d.isAlerting)
    }

    @Test
    fun brieflyFarInMiddle_restartsCount() {
        val d = TooCloseDetector()
        d.feed(25f, 0, 2_400)
        d.onReading(35f, 2_600) // lùi ra 1 khung hình → đếm lại từ đầu
        val events = d.feed(25f, 2_800, 6_000)
        assertEquals(listOf(5_800L to Event.ALERT_STARTED), events)
    }

    @Test
    fun alerting_movesBackFor1Second_clears() {
        val d = TooCloseDetector()
        d.feed(25f, 0, 3_000)
        val events = d.feed(35f, 3_200, 5_000)
        assertEquals(listOf(4_200L to Event.ALERT_CLEARED), events)
        assertFalse(d.isAlerting)
    }

    @Test
    fun alerting_faceLost_staysAlerting() {
        val d = TooCloseDetector()
        d.feed(25f, 0, 3_000)
        assertTrue(d.feed(null, 3_200, 10_000).isEmpty())
        assertTrue(d.isAlerting) // không thấy trẻ → không tự phát tiếp
    }

    @Test
    fun counting_faceLost_cancelsCount() {
        val d = TooCloseDetector()
        d.feed(25f, 0, 2_000)
        d.onReading(null, 2_200)
        val events = d.feed(25f, 2_400, 5_000)
        assertTrue(events.isEmpty()) // chỉ mới gần 2,6 giây kể từ khi thấy lại
    }

    @Test
    fun exactlyAtThreshold_isNotTooClose() {
        val d = TooCloseDetector()
        assertTrue(d.feed(30f, 0, 10_000).isEmpty())
    }
}
