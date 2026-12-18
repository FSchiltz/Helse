import 'package:material_ui/material_ui.dart';

class TouchAreaOverlay extends StatefulWidget {
  final Widget child;
  final double radius;
  final Color? color;
  final bool enabled;

  const TouchAreaOverlay({super.key, required this.child, this.radius = 20, this.color, this.enabled = true});

  @override
  State<TouchAreaOverlay> createState() => _TouchAreaOverlayState();
}

class _TouchAreaOverlayState extends State<TouchAreaOverlay> {
  Offset? _pointerPosition;

  @override
  Widget build(BuildContext context) {
    final color = widget.color ?? Theme.of(context).colorScheme.primaryContainer;
    return MouseRegion(
      onHover: (event) {
        setState(() => _pointerPosition = event.localPosition);
      },
      onExit: (_) {
        setState(() => _pointerPosition = null);
      },
      child: Listener(
        onPointerDown: (event) {
          setState(() => _pointerPosition = event.localPosition);
        },
        onPointerMove: (event) {
          setState(() => _pointerPosition = event.localPosition);
        },
        child: Stack(
          children: [
            widget.child,

            if (widget.enabled && _pointerPosition != null)
              Positioned(
                left: _pointerPosition!.dx - widget.radius,
                top: _pointerPosition!.dy - widget.radius,
                child: IgnorePointer(
                  child: Container(
                    width: widget.radius * 2,
                    height: widget.radius * 2,
                    decoration: BoxDecoration(
                      color: color.withValues(alpha: 0.15),
                      shape: BoxShape.circle,
                      border: Border.all(color: color, width: 2),
                    ),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}
