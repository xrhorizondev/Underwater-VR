"""Rebuild finger pose deltas from the original GLB bind skeleton.

Uses only Python's standard library. Preserves prepared vertices, normals,
UVs, colors, triangles, cuff, and contact labels; replaces the two pose fields.
"""
import json
import math
import pathlib
import struct

ROOT = pathlib.Path(__file__).resolve().parent.parent


def subtract(a, b):
    return tuple(x - y for x, y in zip(a, b))


def cross(a, b):
    return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])


def rotate(point, pivot, axis, angle):
    length = math.sqrt(sum(x*x for x in axis))
    if length < 1e-8:
        return point
    axis = tuple(x/length for x in axis)
    p = subtract(point, pivot)
    c, s = math.cos(angle), math.sin(angle)
    dot = sum(x*y for x, y in zip(axis, p))
    tangent = cross(axis, p)
    return tuple(pivot[k] + p[k]*c + tangent[k]*s + axis[k]*dot*(1-c) for k in range(3))


def inverse(matrix):
    rows = [[matrix[c*4+r] for c in range(4)] + [float(r == c) for c in range(4)] for r in range(4)]
    for col in range(4):
        pivot = max(range(col, 4), key=lambda r: abs(rows[r][col]))
        rows[col], rows[pivot] = rows[pivot], rows[col]
        divisor = rows[col][col]
        rows[col] = [x/divisor for x in rows[col]]
        for row in range(4):
            if row != col:
                scale = rows[row][col]
                rows[row] = [x-scale*y for x, y in zip(rows[row], rows[col])]
    return [row[4:] for row in rows]


def generate(side):
    data = (ROOT / 'Tools' / f'glove-{side.lower()}.glb').read_bytes()
    length = struct.unpack_from('<I', data, 12)[0]
    doc = json.loads(data[20:20+length])
    blob = data[28+length:]

    def accessor(index):
        a = doc['accessors'][index]
        view = doc['bufferViews'][a['bufferView']]
        count = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]
        kind = {5121: 'B', 5123: 'H', 5125: 'I', 5126: 'f'}[a['componentType']]
        fmt = '<' + kind*count
        stride = view.get('byteStride', struct.calcsize(fmt))
        offset = view.get('byteOffset', 0) + a.get('byteOffset', 0)
        return [struct.unpack_from(fmt, blob, offset+i*stride) for i in range(a['count'])]

    skin = doc['skins'][0]
    names = [doc['nodes'][j]['name'] for j in skin['joints']]
    bind = [inverse(m) for m in accessor(skin['inverseBindMatrices'])]
    joints = [tuple(m[k][3] for k in range(3)) for m in bind]
    wrist = joints[names.index('wrist')]
    sign = 1 if side == 'Left' else -1

    def axes(p):
        return (-sign*p[2], -sign*p[0], -p[1]-.065)

    joints = [axes(subtract(p, wrist)) for p in joints]
    attr = doc['meshes'][0]['primitives'][0]['attributes']
    joint_ids, weights = accessor(attr['JOINTS_0']), accessor(attr['WEIGHTS_0'])
    source_positions = [axes(subtract(p, wrist)) for p in accessor(attr['POSITION'])]
    path = ROOT / 'Assets' / 'Ocean' / 'Resources' / f'Glove{side}.bytes'
    prepared = bytearray(path.read_bytes())
    vertices, _ = struct.unpack_from('<ii', prepared)
    maximum = [0., 0.]
    chains = {}
    for digit in ['index-finger', 'middle-finger', 'ring-finger', 'pinky-finger', 'thumb']:
        suffixes = ['phalanx-proximal', 'phalanx-intermediate', 'phalanx-distal', 'tip']
        chain = [names.index(digit+'-'+suffix) for suffix in suffixes if digit+'-'+suffix in names]
        for k, bone in enumerate(chain):
            rotations = []
            for joint in chain[:min(k+1, len(chain)-1)]:
                index = chain.index(joint)
                forward = subtract(joints[chain[index+1]], joints[joint])
                axis = cross(forward, (0, -1, 0))
                angle = (.62 if digit == 'thumb' else [.8, .95, .55][index])
                rotations.append((joints[joint], axis, angle))
            chains[bone] = (0 if digit == 'index-finger' else 1, rotations)
    for vertex in range(vertices):
        offset = 8 + vertex*68
        position = struct.unpack_from('<3f', prepared, offset)
        delta = [[0., 0., 0.], [0., 0., 0.]]
        if vertex < len(joint_ids):
            error = math.dist(position, source_positions[vertex])
            if error > .001:
                raise ValueError(f'{side} prepared/source vertex {vertex} mismatch: {error}')
            for bone, weight in zip(joint_ids[vertex], weights[vertex]):
                if weight <= 0 or bone not in chains:
                    continue
                channel, rotations = chains[bone]
                posed = position
                for pivot, axis, angle in reversed(rotations):
                    posed = rotate(posed, pivot, axis, angle)
                for k in range(3):
                    delta[channel][k] += (posed[k]-position[k])*weight
        for channel in range(2):
            struct.pack_into('<3f', prepared, offset+44+channel*12, *delta[channel])
            maximum[channel] = max(maximum[channel], math.sqrt(sum(x*x for x in delta[channel])))
    if min(maximum) < .03:
        raise ValueError(f'{side} missing finger articulation: {maximum}')
    path.write_bytes(prepared)
    print(f'{side}: vertices={vertices}, max trigger/grip travel={maximum}; original surface preserved')


if __name__ == '__main__':
    for hand in ['Left', 'Right']:
        generate(hand)
