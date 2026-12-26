package main

import (
	"fmt"
	"reflect"

	"github.com/ebitengine/purego"
)

// GTK 3.22+ is loaded on demand. In particular, --self-test works on a
// machine without X11, and the app doesn't need build-time GTK headers.
func loadLinuxAPI(library string, table any) error {
	lib, err := purego.Dlopen(library, purego.RTLD_NOW|purego.RTLD_LOCAL)
	if err != nil {
		return fmt.Errorf("加载 %s 失败: %w", library, err)
	}
	// dlsym also looks up symbols in the library's linked dependencies.
	v := reflect.ValueOf(table).Elem()
	for i := 0; i < v.NumField(); i++ {
		symbol := v.Type().Field(i).Tag.Get("c")
		addr, err := purego.Dlsym(lib, symbol)
		if err != nil {
			return fmt.Errorf("缺少 %s: %w", symbol, err)
		}
		purego.RegisterFunc(v.Field(i).Addr().Interface(), addr)
	}
	return nil
}

type gdkRectangle struct{ x, y, width, height int32 }

type gtkAPI struct {
	Backends func(string)                                                   `c:"gdk_set_allowed_backends"`
	Init     func(uintptr, uintptr) int32                                   `c:"gtk_init_check"`
	Main     func()                                                         `c:"gtk_main"`
	Quit     func()                                                         `c:"gtk_main_quit"`
	Timeout  func(uint32, uintptr, uintptr) uint32                          `c:"g_timeout_add"`
	Connect  func(uintptr, string, uintptr, uintptr, uintptr, int32) uint64 `c:"g_signal_connect_data"`
	Unref    func(uintptr)                                                  `c:"g_object_unref"`

	Window      func(int32) uintptr                                     `c:"gtk_window_new"`
	Title       func(uintptr, string)                                   `c:"gtk_window_set_title"`
	Icon        func(uintptr, uintptr)                                  `c:"gtk_window_set_icon"`
	Resize      func(uintptr, int32, int32)                             `c:"gtk_window_resize"`
	Move        func(uintptr, int32, int32)                             `c:"gtk_window_move"`
	Above       func(uintptr, int32)                                    `c:"gtk_window_set_keep_above"`
	Focusable   func(uintptr, int32)                                    `c:"gtk_window_set_accept_focus"`
	Present     func(uintptr)                                           `c:"gtk_window_present"`
	Paintable   func(uintptr, int32)                                    `c:"gtk_widget_set_app_paintable"`
	SetVisual   func(uintptr, uintptr)                                  `c:"gtk_widget_set_visual"`
	Realize     func(uintptr)                                           `c:"gtk_widget_realize"`
	Native      func(uintptr) uintptr                                   `c:"gtk_widget_get_window"`
	QueueDraw   func(uintptr)                                           `c:"gtk_widget_queue_draw"`
	Show        func(uintptr)                                           `c:"gtk_widget_show_all"`
	IsVisible   func(uintptr) int32                                     `c:"gtk_widget_get_visible"`
	Hide        func(uintptr)                                           `c:"gtk_widget_hide"`
	Destroy     func(uintptr)                                           `c:"gtk_widget_destroy"`
	PassThrough func(uintptr, int32)                                    `c:"gdk_window_set_pass_through"`
	Raise       func(uintptr)                                           `c:"gdk_window_raise"`
	Shape       func(uintptr, uintptr, int32, int32)                    `c:"gdk_window_shape_combine_region"`
	InputShape  func(uintptr, uintptr, int32, int32)                    `c:"gdk_window_input_shape_combine_region"`
	InputShapes func(uintptr) int32                                     `c:"gdk_display_supports_input_shapes"`
	EmptyRegion func() uintptr                                          `c:"cairo_region_create"`
	Region      func(uintptr) uintptr                                   `c:"gdk_cairo_region_create_from_surface"`
	FreeRegion  func(uintptr)                                           `c:"cairo_region_destroy"`
	Screen      func() uintptr                                          `c:"gdk_screen_get_default"`
	Visual      func(uintptr) uintptr                                   `c:"gdk_screen_get_rgba_visual"`
	Composite   func(uintptr) int32                                     `c:"gdk_screen_is_composited"`
	Display     func() uintptr                                          `c:"gdk_display_get_default"`
	Root        func() uintptr                                          `c:"gdk_get_default_root_window"`
	Seat        func(uintptr) uintptr                                   `c:"gdk_display_get_default_seat"`
	Pointer     func(uintptr) uintptr                                   `c:"gdk_seat_get_pointer"`
	Position    func(uintptr, uintptr, *int32, *int32, *uint32) uintptr `c:"gdk_window_get_device_position"`
	Monitor     func(uintptr, int32, int32) uintptr                     `c:"gdk_display_get_monitor_at_point"`
	Workarea    func(uintptr, *gdkRectangle)                            `c:"gdk_monitor_get_workarea"`
	Scale       func(uintptr) int32                                     `c:"gdk_monitor_get_scale_factor"`

	Box         func(int32, int32) uintptr                   `c:"gtk_box_new"`
	Pack        func(uintptr, uintptr, int32, int32, uint32) `c:"gtk_box_pack_start"`
	Add         func(uintptr, uintptr)                       `c:"gtk_container_add"`
	Border      func(uintptr, uint32)                        `c:"gtk_container_set_border_width"`
	Label       func(string) uintptr                         `c:"gtk_label_new"`
	Button      func(string) uintptr                         `c:"gtk_button_new_with_label"`
	Check       func(string) uintptr                         `c:"gtk_check_button_new_with_label"`
	Checked     func(uintptr) int32                          `c:"gtk_toggle_button_get_active"`
	CheckState  func(uintptr, int32)                         `c:"gtk_toggle_button_set_active"`
	Sensitive   func(uintptr, int32)                         `c:"gtk_widget_set_sensitive"`
	Image       func(uintptr) uintptr                        `c:"gtk_image_new_from_pixbuf"`
	Link        func(string, string) uintptr                 `c:"gtk_link_button_new_with_label"`
	Combo       func() uintptr                               `c:"gtk_combo_box_text_new"`
	Append      func(uintptr, string)                        `c:"gtk_combo_box_text_append_text"`
	Active      func(uintptr) int32                          `c:"gtk_combo_box_get_active"`
	Select      func(uintptr, int32)                         `c:"gtk_combo_box_set_active"`
	Tray        func(uintptr) uintptr                        `c:"gtk_status_icon_new_from_pixbuf"`
	Tooltip     func(uintptr, string)                        `c:"gtk_status_icon_set_tooltip_text"`
	IconVisible func(uintptr, int32)                         `c:"gtk_status_icon_set_visible"`

	NewSurface  func(int32, int32, int32) uintptr                 `c:"cairo_image_surface_create"`
	Data        func(uintptr) *byte                               `c:"cairo_image_surface_get_data"`
	Pixbuf      func(uintptr, int32, int32, int32, int32) uintptr `c:"gdk_pixbuf_get_from_surface"`
	DeviceScale func(uintptr, float64, float64)                   `c:"cairo_surface_set_device_scale"`
	Flush       func(uintptr)                                     `c:"cairo_surface_flush"`
	Dirty       func(uintptr)                                     `c:"cairo_surface_mark_dirty"`
	FreeSurface func(uintptr)                                     `c:"cairo_surface_destroy"`
	Operator    func(uintptr, int32)                              `c:"cairo_set_operator"`
	Source      func(uintptr, uintptr, float64, float64)          `c:"cairo_set_source_surface"`
	Paint       func(uintptr)                                     `c:"cairo_paint"`
}

func (g *gtkAPI) on(widget uintptr, signal string, callback any) {
	g.Connect(widget, signal, purego.NewCallback(callback), 0, 0, 0)
}
