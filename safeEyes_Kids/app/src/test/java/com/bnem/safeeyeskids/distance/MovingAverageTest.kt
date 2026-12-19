package com.bnem.safeeyeskids.distance

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

class MovingAverageTest {

    @Test
    fun average_ofSamplesInsideWindow() {
        val avg = MovingAverage(windowMs = 1_000)
        avg.add(10f, 0)
        avg.add(20f, 200)
        assertEquals(20f, avg.add(30f, 400), 0.001f) // (10+20+30)/3
    }

    @Test
    fun oldSamples_areDropped() {
        val avg = MovingAverage(windowMs = 1_000)
        avg.add(100f, 0)
        avg.add(10f, 900)
        // Ở thời điểm 1500 ms, mẫu lúc 0 ms đã quá 1 giây → bị bỏ.
        assertEquals(15f, avg.add(20f, 1_500), 0.001f)
    }

    @Test
    fun reset_clearsSamples() {
        val avg = MovingAverage(windowMs = 1_000)
        avg.add(10f, 0)
        avg.reset()
        assertNull(avg.average())
    }
}
