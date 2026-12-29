# Kindling grammar, version 0

Status: normative for Phase 0. The design reasoning is in
[`docs/03-architecture/03-behaviour-system.md`](../../docs/03-architecture/03-behaviour-system.md)
and decision [0004](../../docs/06-decisions/0004-behaviours-as-typed-ports-with-text-duality.md);
this document is the grammar.

Kindling is the canonical text form of an Ember. It is a printer and a parser for one model, so
the same Ember is a graph in VR, text in Studio and an input to a model, and none of the three can
drift from the others. The graph is generated from the model, never the other way round.

Phase 0 settles the **grammar** and the **canonical printer**, and implements the **structure
subset**: everything in an Ember that has a type and a name, which is what a schema is.
Expressions, statements and bodies are preserved verbatim as source text and compiled in Phase 1
with the VM. This document marks what is settled and what Phase 1 owns.

## Lexical rules

- Source is UTF-8. Lines end in `\n`; a printer never emits `\r`.
- Comments start with `//` and run to the end of the line. They are **annotations**: preserved
  through a parse and print, attached to the declaration that follows.
- Identifiers: `[a-z][A-Za-z0-9_]*` for values, ports and functions (lowerCamel); `[A-Z][A-Za-z0-9_]*`
  for Ember names and types (UpperCamel); `[a-z][a-z0-9]*(\.[a-z][A-Za-z0-9]*)+` for a pack name.
- Keywords are reserved and lowercase: `ember pack param input output event state signal drive
  on fun test shape needs implements sync when given expect recover`.
- Literals: integers `42`, `-7`; floats `0.6`, `1e-3`; `true false none`; strings `"..."` with
  `\"` and `\\`; durations `0.6 s`, `120 ms`; angles `95 deg`, `1.5 rad`; colours `#rrggbb`.
- White space is spaces and tabs and is not significant. **Indentation is not significant**: the
  printer indents two spaces for readers, and the parser ignores it.

## Grammar

EBNF. `{ }` is zero or more, `[ ]` is optional, terminals are quoted.

```ebnf
file        = pack , { ember } ;
pack        = "pack" , packName , "{" , "}" ;             (* Phase 0: a name; members come later *)
ember       = "ember" , TypeName , "{" , { declaration } , "}" ;

declaration = needs | implements | param | input | output | event
            | state | signal | drive | handler | fun | test | shape ;

needs       = "needs" , "[" , [ callName , { "," , callName } ] , "]" ;
implements  = "implements" , ifaceName , { "," , ifaceName } ;
param       = "param" , ident , ":" , type , [ "=" , expression ] ;
input       = "input" , ident , ":" , type , [ "=" , expression ] ;
output      = "output" , ident , ":" , type , [ "=" , expression ] ;
event       = "event" , ident , [ "(" , [ ident , { "," , ident } ] , ")" ] ;
state       = "state" , ident , ":" , type , [ "(" , "sync" , ":" , syncClass , ")" ] , [ "=" , expression ] ;
signal      = "signal" , ident , ":" , type , "=" , expression ;
drive       = "drive" , propertyPath , ":=" , expression ;
handler     = "on" , sourceEvent , [ "(" , ident , ")" ] , [ "when" , expression ] , "->" , body ;
fun         = "fun" , ident , [ "(" , [ ident , { "," , ident } ] , ")" ] , body ;
test        = "test" , string , "{" , { given | when | expect } , "}" ;
shape       = "shape" , [ "(" , [ ident , { "," , ident } ] , ")" ] , "{" , { shapeLine } , "}" ;

type        = TypeName , { "." , TypeName } ;              (* resolved against the schema catalogue *)
syncClass   = "local" | "owner" | "keeper" | "stream" ;
propertyPath = ident , "." , ident , { "." , ident } ;     (* Component.field, or entity.field *)
sourceEvent = ( TypeName , "." ) , ident ;                 (* Knock.Pressed, or a local event *)

(* Phase 1 owns these productions. In Phase 0 the parser records their source text and span. *)
expression  = ? any text up to the end of the line or the matching bracket, balanced ?
body        = "{" , ? balanced text ? , "}"  |  statement , { newline , statement } ;
given       = "given" , ident , "=" , expression , { "," , ident , "=" , expression } ;
when        = "when"  , callOrEvent ;
expect      = "expect" , expression , { "," , expression } ;
```

## What each declaration means

| Declaration | Becomes |
|---|---|
| `param` | A field with `replication: lww`, settable per instance. The default is the expression. |
| `input` | A field bound by the parent. |
| `output` | A field the Ember writes. |
| `event` | An event port with the named parameters. |
| `state` | A field with the sync class as its replication policy: `local` none, `owner` lww, `keeper` keeper, `stream` stream. Default `local`. |
| `signal` | Derived. Not stored, not replicated. Recorded with its expression. |
| `drive` | A declaration that this Ember writes one property. The only way logic writes a property. |
| `on` | A handler: a source event, an optional guard, and a body. |
| `fun` | A function local to the Ember. It never leaves the Ember. |
| `test` | A fixture that runs in Studio, in a headless host and in CI. |
| `shape` | A Chisel script whose parameters are Kindling values. |

## Rules the parser enforces

1. Names are unique within an Ember across params, inputs, outputs, state, signals, events and
   functions. A duplicate is an error naming both lines.
2. A `signal` reads only names declared in the same Ember or its pack's imports. A read of a name
   that does not exist is an error with the span of the read. *(Phase 0 checks names that appear
   as bare identifiers outside strings and comments; Phase 1 resolves the expression tree.)*
3. A `drive` target is `Component.field` or `entity.field`. Driving anything else is an error.
4. A `state` with `sync: owner` or `sync: keeper` must be of a type the replication policy can
   carry; `stream` requires a numeric or vector type. *(Phase 0 records the class; the type
   check arrives with the type catalogue.)*
5. A signal cycle without a delay is an error. *(Phase 1: needs the expression tree.)*
6. The Ember's name together with its pack is a schema name: `pack hearth.doors` and
   `ember Door` give `hearth.doors.Door`. A name that does not fit the schema name pattern is an
   error at the `ember` line.

## Canonical printer

The printer emits the same bytes for the same model every time. A model is any parse result.

- Indentation is two spaces. One declaration per line. No trailing spaces. One final newline.
- Declarations come in this order: `needs`, `implements`, `param`, `input`, `output`, `event`,
  `state`, `signal`, `drive`, `on`, `fun`, `test`, `shape`. Within a kind, source order.
- A blank line separates kinds. None within a kind.
- Keywords are lowercase, followed by one space. `:` and `=` have one space on each side. A `,`
  is followed by one space and preceded by none.
- A list in `[ ]` or `( )` is `a, b, c`; an empty list is `[]` or `()`.
- Expressions and bodies are printed **verbatim** from the source, with the printer's
  indentation applied to each body line. Comments are printed on the line before the declaration
  they annotate, at the declaration's indentation.
- Numbers keep the form they were written in. `0.6` does not become `0.600`.
- A `state` with no sync class prints no `(sync: ...)`. A `param` with no default prints no `=`.
- An `event` with no parameters prints no `()`.

## Errors

A parse failure is a typed error with the code `ValidationFailed`, the path `line:L column:C`,
and a message that quotes the token found and says what was expected. Parsing never throws for
bad input.

## Vectors

Under [`vectors/`](vectors/), each file is a Kindling source and a JSON expectation:

| File | Shows |
|---|---|
| `door.kindling` | The reference Ember: every declaration kind. |
| `minimal.kindling` | An Ember with one param. |
| `sync.kindling` | Every sync class on state. |
| `handlers.kindling` | Handlers with and without a guard; a function; a test. |
| `comments.kindling` | Comments as annotations, preserved through print. |
| `bad-duplicate.kindling` | A duplicate name: an error naming both lines. |
| `bad-keyword.kindling` | A keyword used as a value name. |
| `bad-drive.kindling` | A drive whose target is not a property path. |

A vector passes when `print(parse(source))` equals the `printed` member and the parse result
equals the `model` member (or the error equals the `error` member).

## What Phase 1 adds

The expression grammar and its typed result; the statement grammar for bodies; name resolution
inside expressions; the signal graph and cycle detection; compilation to the typed stack machine;
`test` execution. The structure settled here does not change: a Phase 1 parser reads the same
declarations and fills in what Phase 0 kept as text.
