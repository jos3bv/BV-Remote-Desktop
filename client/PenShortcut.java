// BV Remote Desktop · GPL-3.0
package com.limelight;

import android.os.Build;
import android.view.KeyEvent;
import android.view.MotionEvent;

/** One context click per stylus-button press in hover. Contact stays on the native pen path. */
final class PenShortcut {
    interface Sink {
        void rightClick(short x, short y, short width, short height);
    }

    // Some Android versions report the stylus barrel as a secondary mouse button.
    static final int PRIMARY = MotionEvent.BUTTON_STYLUS_PRIMARY | MotionEvent.BUTTON_SECONDARY;
    private final Sink sink;
    private boolean hovering, contact, motionDown, keyDown, consumed;
    private short x, y, width, height;

    PenShortcut(Sink sink) {
        this.sink = sink;
    }

    void reset() {
        hovering = contact = motionDown = keyDown = consumed = false;
    }

    boolean suppressBarrel() {
        return consumed;
    }

    private void press() {
        consumed = hovering && !contact;
        if (consumed) {
            sink.rightClick(x, y, width, height);
        }
    }

    // Android 14+ can deliver the same physical press through KeyEvent and MotionEvent.
    boolean key(KeyEvent event) {
        if (event.getKeyCode() != KeyEvent.KEYCODE_STYLUS_BUTTON_PRIMARY) return false;
        if (event.getAction() == KeyEvent.ACTION_UP) {
            boolean handled = keyDown && consumed;
            keyDown = false;
            if (!motionDown) consumed = false;
            return handled;
        }
        if (event.getAction() != KeyEvent.ACTION_DOWN || !hovering || contact) return false;
        if (event.getRepeatCount() == 0 && !keyDown && !motionDown) press();
        keyDown = true;
        return consumed;
    }

    /** True consumes a button-only event. Always forward native hover and stroke samples. */
    boolean motion(MotionEvent event, float offsetX, float offsetY, int w, int h) {
        int action = event.getActionMasked();
        if (action == MotionEvent.ACTION_CANCEL) {
            reset();
            return false;
        }
        int index = event.getActionIndex();
        if (index >= event.getPointerCount() || event.getToolType(index) != MotionEvent.TOOL_TYPE_STYLUS) {
            return false;
        }
        boolean wasConsumed = consumed;
        boolean button = action == MotionEvent.ACTION_BUTTON_PRESS || action == MotionEvent.ACTION_BUTTON_RELEASE;
        int changed = button && Build.VERSION.SDK_INT >= 23 ? event.getActionButton() : 0;
        boolean down = (event.getButtonState() & PRIMARY) != 0;
        if ((changed & PRIMARY) != 0) down = action == MotionEvent.ACTION_BUTTON_PRESS;

        switch (action) {
            case MotionEvent.ACTION_HOVER_EXIT:
                // Android can leave hover just before a tip-down with the button still held.
                hovering = false;
                if (!down) reset();
                return false;
            case MotionEvent.ACTION_UP:
            case MotionEvent.ACTION_POINTER_UP:
                contact = hovering = false;
                break;
            case MotionEvent.ACTION_DOWN:
            case MotionEvent.ACTION_POINTER_DOWN:
            case MotionEvent.ACTION_MOVE:
                contact = true;
                hovering = false;
                break;
            case MotionEvent.ACTION_HOVER_ENTER:
            case MotionEvent.ACTION_HOVER_MOVE:
                contact = false;
                // Fall through to update absolute coordinates.
            case MotionEvent.ACTION_BUTTON_PRESS:
            case MotionEvent.ACTION_BUTTON_RELEASE:
                float px = event.getX(index) - offsetX;
                float py = event.getY(index) - offsetY;
                hovering = !contact && w > 1 && h > 1 && w <= Short.MAX_VALUE && h <= Short.MAX_VALUE
                        && px >= 0 && px < w && py >= 0 && py < h;
                if (hovering) {
                    x = (short)px;
                    y = (short)py;
                    width = (short)w;
                    height = (short)h;
                }
                break;
            default:
                return false;
        }
        if (down && !motionDown && !keyDown) press();
        motionDown = down;
        if (!motionDown && !keyDown) consumed = false;
        return button && (changed == 0 || (changed & PRIMARY) != 0) && (wasConsumed || consumed);
    }
}
