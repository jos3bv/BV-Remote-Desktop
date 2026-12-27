// Runs on an Android emulator with the same PenShortcut source as the application.
package com.limelight;

import android.view.InputDevice;
import android.view.KeyEvent;
import android.view.MotionEvent;

import static android.view.MotionEvent.*;

public final class CheckPen implements PenShortcut.Sink {
    private int clicks;
    private final PenShortcut pen = new PenShortcut(this);

    private static void check(boolean ok, String what) {
        if (!ok) throw new AssertionError(what);
    }

    @Override
    public void rightClick(short x, short y, short width, short height) {
        check(x == 110 && y == 250 && width == 1920 && height == 1080, "offset/coordinates");
        clicks++;
    }

    private boolean stylus(int action, int buttons) {
        return send(action, buttons, TOOL_TYPE_STYLUS, 130);
    }

    private boolean send(int action, int buttons, int tool, float x) {
        PointerProperties p = new PointerProperties();
        p.id = 0;
        p.toolType = tool;
        PointerCoords c = new PointerCoords();
        c.x = x;
        c.y = 310;
        c.pressure = action == ACTION_MOVE ? 0.65f : 0;
        c.setAxisValue(AXIS_TILT, 0.3f);
        MotionEvent event = MotionEvent.obtain(1, 2, action, 1, new PointerProperties[]{p},
                new PointerCoords[]{c}, 0, buttons, 1, 1, 1, 0, InputDevice.SOURCE_STYLUS, 0);
        try {
            boolean handled = pen.motion(event, 20, 60, 1920, 1080);
            check(event.getPressure() == c.pressure && event.getAxisValue(AXIS_TILT) == 0.3f,
                    "pen sample mutated");
            return handled;
        } finally {
            event.recycle();
        }
    }

    private boolean key(int action, int repeat) {
        return pen.key(new KeyEvent(1, 2, action, KeyEvent.KEYCODE_STYLUS_BUTTON_PRIMARY, repeat));
    }

    private void run() {
        int side = BUTTON_STYLUS_PRIMARY;
        check(!stylus(ACTION_HOVER_ENTER, 0), "native hover");
        check(stylus(ACTION_BUTTON_PRESS, side) && clicks == 1, "click on press before contact");
        check(pen.suppressBarrel(), "duplicate barrel event");
        for (int i = 0; i < 40; i++) check(!stylus(ACTION_HOVER_MOVE, side), "hover lost");
        check(clicks == 1 && stylus(ACTION_BUTTON_RELEASE, 0), "held button repeated");
        check(!pen.suppressBarrel(), "release");
        stylus(ACTION_HOVER_MOVE, side);
        stylus(ACTION_HOVER_MOVE, 0);
        check(clicks == 2, "button state without explicit press");
        check(key(KeyEvent.ACTION_DOWN, 0) && clicks == 3, "key only");
        key(KeyEvent.ACTION_DOWN, 1);
        stylus(ACTION_BUTTON_PRESS, side);
        stylus(ACTION_HOVER_MOVE, side);
        key(KeyEvent.ACTION_UP, 0);
        stylus(ACTION_BUTTON_RELEASE, 0);
        check(clicks == 3, "duplicate key and motion");
        stylus(ACTION_HOVER_EXIT, 0);
        check(!key(KeyEvent.ACTION_DOWN, 0), "out of range");
        check(!stylus(ACTION_DOWN, 0), "native tip down");
        check(!stylus(ACTION_BUTTON_PRESS, side), "native side button in contact");
        check(!stylus(ACTION_MOVE, side) && !pen.suppressBarrel(), "native stroke");
        check(!stylus(ACTION_BUTTON_RELEASE, 0), "native release");
        stylus(ACTION_UP, 0);
        send(ACTION_BUTTON_PRESS, side, TOOL_TYPE_FINGER, 130);
        send(ACTION_BUTTON_PRESS, side, TOOL_TYPE_ERASER, 130);
        send(ACTION_BUTTON_PRESS, side, TOOL_TYPE_MOUSE, 130);
        send(ACTION_HOVER_MOVE, side, TOOL_TYPE_STYLUS, 10);
        stylus(ACTION_CANCEL, 0);
        check(clicks == 3, "unexpected shortcut");
        stylus(ACTION_HOVER_ENTER, 0);
        stylus(ACTION_BUTTON_PRESS, BUTTON_SECONDARY);
        check(clicks == 4, "legacy barrel bit");
        pen.reset();
        check(!pen.suppressBarrel() && !key(KeyEvent.ACTION_DOWN, 0), "loss of focus");
        System.out.println("PASS: hover click, coordinates, hold, release, key/motion deduplication, contact, pressure, tilt, cancellation");
    }

    public static void main(String[] args) {
        new CheckPen().run();
    }
}
