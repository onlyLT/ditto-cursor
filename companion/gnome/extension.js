import Cairo from 'cairo';
import Clutter from 'gi://Clutter';
import GLib from 'gi://GLib';
import St from 'gi://St';
import {Extension} from 'resource:///org/gnome/shell/extensions/extension.js';
import * as Main from 'resource:///org/gnome/shell/ui/main.js';
import * as PanelMenu from 'resource:///org/gnome/shell/ui/panelMenu.js';
import * as PopupMenu from 'resource:///org/gnome/shell/ui/popupMenu.js';
import {Motion} from './motion.js';

const names = ['百变怪', '皮卡丘', '妙蛙种子', '小火龙', '杰尼龟',
    '伊布', '胖丁', '耿鬼', '卡比兽', '月亮伊布'];
const now = () => GLib.get_monotonic_time() / 1000;

function mouseButtons(mask) {
    return (mask & Clutter.ModifierType.BUTTON1_MASK ? 1 : 0) |
        (mask & Clutter.ModifierType.BUTTON2_MASK ? 2 : 0) |
        (mask & Clutter.ModifierType.BUTTON3_MASK ? 4 : 0);
}

function draw(area, sheet, frame) {
    if (!frame || !sheet)
        return;
    const [width, height] = area.get_surface_size();
    const tile = sheet.getWidth() / 8;
    const cr = area.get_context();
    try {
        if (frame.mirror)
            cr.translate(width, 0);
        cr.scale((frame.mirror ? -1 : 1) * width / tile, height / tile);
        cr.setSourceSurface(sheet, -frame.col * tile, -frame.row * tile);
        cr.paint();
    } finally {
        cr.$dispose();
    }
}

export default class DittoCursor extends Extension {
    enable() {
        // GNOME disables user-mode extensions at lock. Only preferences
        // survive a disable/enable pair, never the pointer state or timers.
        this._motion = new Motion(this._form ?? 0);
        this._motion.size = this._size ?? 36;
        this._motion.speed = this._speed ?? 21;
        this._motion.doubleClick = this._double ?? true;
        this._opacity ??= 255;
        this._paused ??= false;
        try {
            this._area = new St.DrawingArea({reactive: false, can_focus: false, visible: false});
            this._area.set_pivot_point(0.5, 0.5);
            this._area.connect('repaint', area => draw(area, this._sheet, this._frame));
            // Do not register an input region or reserve any work area.
            Main.uiGroup.add_child(this._area);
            this._makeMenu();
            this._theme = St.ThemeContext.get_for_stage(global.stage);
            this._sync();
        } catch (e) {
            this.disable();
            throw e;
        }
    }

    _makeMenu() {
        this._button = new PanelMenu.Button(0.5, 'Ditto Cursor');
        this._label = new St.Label({text: 'Ditto', y_align: Clutter.ActorAlign.CENTER});
        this._button.add_child(this._label);
        const menu = this._button.menu;
        const toggle = (label, state, set) => {
            const item = new PopupMenu.PopupSwitchMenuItem(label, state);
            item.connect('toggled', (_item, value) => set(value));
            menu.addMenuItem(item);
        };
        toggle('显示桌宠', !this._paused, value => {
            this._paused = !value;
            this._sync();
        });
        toggle('双击变身', this._motion.doubleClick, value => {
            this._motion.doubleClick = value;
        });
        menu.addMenuItem(new PopupMenu.PopupSeparatorMenuItem());
        menu.addAction('随机变身', () => this._motion.choose(-1, now()));
        menu.addAction('变回原形', () => this._motion.choose(0, now()));
        menu.addAction('翻个跟头', () => this._motion.spin(now(), false));
        this._choices = [];
        const options = (title, labels, value, set) => {
            const group = new PopupMenu.PopupSubMenuMenuItem(title);
            menu.addMenuItem(group);
            const items = labels.map((label, i) => {
                const item = new PopupMenu.PopupMenuItem(label);
                item.connect('activate', () => set(i));
                group.menu.addMenuItem(item);
                return item;
            });
            this._choices.push(() => {
                const selected = value();
                group.label.text = `${title}  ·  ${labels[selected]}`;
                items.forEach((item, i) => item.setOrnament(i === selected
                    ? PopupMenu.Ornament.DOT : PopupMenu.Ornament.NONE));
            });
        };
        options('形态', names, () => this._motion.form, i => this._motion.choose(i, now()));
        const sizes = [26, 36, 48, 64];
        const speeds = [13, 21, 37];
        const opacities = [255, 204, 153];
        options('大小', sizes.map(n => `${n} px`), () => sizes.indexOf(this._motion.size),
            i => this._motion.size = sizes[i]);
        options('跟随速度', ['悠闲', '标准', '灵敏'], () => speeds.indexOf(this._motion.speed),
            i => this._motion.speed = speeds[i]);
        options('不透明度', ['100%', '80%', '60%'], () => opacities.indexOf(this._opacity),
            i => this._opacity = opacities[i]);
        this._menuSignal = menu.connect('open-state-changed', (_menu, open) => {
            if (open) {
                this._motion.clearPointer();
                this._choices.forEach(update => update());
            }
            this._sync();
        });
        Main.panel.addToStatusArea(this.uuid, this._button);
    }

    _stop() {
        if (this._timer) {
            GLib.Source.remove(this._timer);
            this._timer = 0;
        }
        if (this._scroll) {
            global.stage.disconnect(this._scroll);
            this._scroll = 0;
        }
        this._area?.hide();
    }

    _sync() {
        this._stop();
        this._label.text = this._paused ? 'Ditto Ⅱ' : 'Ditto';
        if (this._paused || this._button.menu.isOpen)
            return;
        // Not every Wayland client forwards scrolls to the Shell. Never
        // grab events from a client or use a generic captured-event handler.
        this._scroll = global.stage.connect('scroll-event', (_actor, event) => {
            const dir = event.get_scroll_direction();
            const delta = dir === Clutter.ScrollDirection.SMOOTH ? event.get_scroll_delta()[1] : 0;
            if (delta || dir === Clutter.ScrollDirection.UP || dir === Clutter.ScrollDirection.DOWN)
                this._motion.spin(now(), delta < 0 || dir === Clutter.ScrollDirection.UP);
            return Clutter.EVENT_PROPAGATE;
        });
        this._tick();
        this._timer = GLib.timeout_add(GLib.PRIORITY_DEFAULT, 16, () => {
            try {
                this._tick();
                return GLib.SOURCE_CONTINUE;
            } catch (e) {
                this._timer = 0;
                this._stop();
                console.error(e);
                return GLib.SOURCE_REMOVE;
            }
        });
    }

    _tick() {
        const [x, y, mask] = global.get_pointer();
        const monitor = Main.layoutManager.monitors.find(m => x >= m.x && x < m.x + m.width &&
            y >= m.y && y < m.y + m.height);
        if (!monitor) {
            this._area.hide();
            return;
        }
        const t = now();
        const frame = this._motion.tick({x, y, t, buttons: mouseButtons(mask)}, monitor,
            this._theme.scale_factor);
        const last = this._frame;
        if (frame.form !== last?.form) {
            const path = this.dir.get_child('assets').get_child(`s${frame.form}.png`).get_path();
            this._sheet = Cairo.ImageSurface.createFromPNG(path);
        }
        this._frame = frame;
        if (last?.side !== frame.side)
            this._area.set_size(frame.side, frame.side);
        if (!last || last.form !== frame.form || last.row !== frame.row ||
            last.col !== frame.col || last.mirror !== frame.mirror)
            this._area.queue_repaint();
        // Position and scale are composited changes; don't rerasterize the
        // sprite just because it moved. Quantize breathing on long idle runs.
        const rest = this._motion.action === 'sleep' || (frame.row === 0 && frame.col === 0);
        const lift = rest ? Math.sin(Math.floor(t / 80) * 80 / 420) * 0.018 : 0;
        this._area.set_scale(1 - lift, 1 + lift);
        this._area.set_position(frame.left, frame.top);
        this._area.opacity = Math.round(this._opacity * frame.opacity);
        this._area.show();
    }

    disable() {
        this._stop();
        if (this._menuSignal)
            this._button.menu.disconnect(this._menuSignal);
        this._menuSignal = 0;
        this._button?.destroy();
        this._area?.destroy();
        if (this._motion) {
            this._form = this._motion.form;
            this._size = this._motion.size;
            this._speed = this._motion.speed;
            this._double = this._motion.doubleClick;
        }
        this._sheet = this._frame = this._area = this._theme = null;
        this._button = this._label = this._choices = this._motion = null;
    }
}
