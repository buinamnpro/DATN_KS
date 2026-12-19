package com.bnem.safeeyeskids.distance

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

class FaceSelectorTest {

    // Bé ngồi gần (mặt to, bên trái ảnh), bố ngồi xa (mặt nhỏ, bên phải ảnh).
    private val childBox = FaceBox(50f, 100f, 250f, 330f)
    private val parentBox = FaceBox(300f, 120f, 400f, 240f)

    @Test
    fun pickNearest_choosesLargestFace() {
        val faces = listOf("bố" to parentBox, "bé" to childBox)
        assertEquals("bé", FaceSelector.pickNearest(faces) { it.second }?.first)
    }

    @Test
    fun pickNearest_emptyList_returnsNull() {
        assertNull(FaceSelector.pickNearest(emptyList<FaceBox>()) { it })
    }

    @Test
    fun matchIris_takesIrisInsideChosenFace_evenIfOtherFaceListedFirst() {
        val parentIris = IrisCandidate(350f, 170f, diameterPx = 12f)
        val childIris = IrisCandidate(150f, 190f, diameterPx = 25f)
        // MediaPipe liệt kê mặt bố trước – đây chính là lỗi cũ khi lấy "mặt đầu tiên".
        val matched = FaceSelector.matchIris(childBox, listOf(parentIris, childIris))
        assertEquals(25f, matched!!.diameterPx, 0.001f)
    }

    @Test
    fun matchIris_noIrisInsideFace_returnsNull() {
        val parentIris = IrisCandidate(350f, 170f, diameterPx = 12f)
        assertNull(FaceSelector.matchIris(childBox, listOf(parentIris)))
    }

    @Test
    fun matchIris_twoInside_choosesClosestToCenter() {
        val near = IrisCandidate(childBox.centerX + 5f, childBox.centerY, 25f)
        val edge = IrisCandidate(childBox.left + 2f, childBox.top + 2f, 9f)
        assertEquals(25f, FaceSelector.matchIris(childBox, listOf(edge, near))!!.diameterPx, 0.001f)
    }
}
